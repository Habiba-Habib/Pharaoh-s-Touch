"""Webcam gesture service and TCP client for Pharaoh's Touch."""
from __future__ import annotations
import argparse
import json
import os
import sys
import time
import types
from dataclasses import asdict
from collections import deque

# MediaPipe imports its optional audio task package even though this service
# only uses hand tracking. On some Windows machines PortAudio blocks forever
# while sounddevice initializes. Supplying the unused interface prevents that
# driver initialization without changing any webcam or gesture behaviour.
_sounddevice_stub = types.ModuleType("sounddevice")
_sounddevice_stub.InputStream = object
sys.modules["sounddevice"] = _sounddevice_stub

import cv2
import mediapipe as mp
try:
    from .gesture_detection import Gesture, GestureClassifier
    from .tcp_client import GestureMessage, GestureTcpClient
    from .palm_walk import PalmWalk
    from .pointer_filter import PointerFilter
    from .palm_steering import PalmSteering
except ImportError:
    from gesture_detection import Gesture, GestureClassifier
    from tcp_client import GestureMessage, GestureTcpClient
    from palm_walk import PalmWalk
    from pointer_filter import PointerFilter
    from palm_steering import PalmSteering

class StableGesture:
    """Gesture voting with extra fist activation and release hysteresis."""
    def __init__(self, frames=3, fist_frames=5, fist_release_frames=3):
        self.history = deque(maxlen=max(frames, fist_frames))
        self.value = Gesture.IDLE
        self.frames = frames
        self.fist_frames = fist_frames
        self.fist_release_frames = fist_release_frames
    def update(self, value):
        if self.value == Gesture.PINCH and value != Gesture.PINCH:
            self.value = Gesture.IDLE
        if value == Gesture.IDLE:
            self.history.clear()
            self.value = Gesture.IDLE
            return self.value
        self.history.append(value)
        # Pinch and two-finger movement are interaction/movement gestures where
        # responsiveness matters. Two agreeing frames still reject a one-frame
        # classification spike while removing roughly 50 ms of latency.
        required = 2 if value in (Gesture.PINCH, Gesture.TWO_FINGERS, Gesture.OPEN_PALM) else self.frames
        if value == Gesture.CLOSED_FIST:
            required = self.fist_frames
        if value == Gesture.THUMBS_DOWN:
            required = max(5, self.frames)
        if self.value == Gesture.CLOSED_FIST and value != Gesture.CLOSED_FIST:
            required = self.fist_release_frames
        if len(self.history) >= required and all(item == value for item in list(self.history)[-required:]):
            self.value = value
        return self.value

def parse_args():
    p = argparse.ArgumentParser(description="Track hands and control the Unity museum")
    p.add_argument("--camera", type=int, default=0)
    p.add_argument("--host", default="127.0.0.1")
    p.add_argument("--port", type=int, default=5055)
    p.add_argument("--no-network", action="store_true")
    p.add_argument("--stop-file", help=argparse.SUPPRESS)
    return p.parse_args()

def open_camera(camera_index):
    """Try Windows capture backends and require a usable frame."""
    for backend in (cv2.CAP_DSHOW, cv2.CAP_MSMF, cv2.CAP_ANY):
        camera = cv2.VideoCapture(camera_index, backend)
        if camera.isOpened():
            camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            camera.set(cv2.CAP_PROP_FPS, 30)
            camera.set(cv2.CAP_PROP_BUFFERSIZE, 1)
            for _ in range(10):
                ok, frame = camera.read()
                if ok and frame is not None:
                    print(f"Webcam {camera_index} ready (backend {backend}).", flush=True)
                    return camera
                time.sleep(.05)
        camera.release()
    return None

def run(camera_index=0, host="127.0.0.1", port=5055, no_network=False, stop_file=None):
    hands_api = mp.solutions.hands
    classifier = GestureClassifier()
    stable = StableGesture()
    palm_walk = PalmWalk()
    pointer_filter = PointerFilter()
    steering = PalmSteering()
    transport = None if no_network else GestureTcpClient(host, port)
    camera = open_camera(camera_index)
    if camera is None:
        print(f"ERROR: Could not read webcam {camera_index}. Check Windows camera permissions and close other camera apps.", file=sys.stderr)
        return 1
    sx = sy = .5
    last_logged_gesture, last_log_time = None, 0.0
    last_sent_gesture, last_send_time = None, 0.0
    pending_dx = pending_dy = 0.0
    steer_x = .5
    last_palm_time = float("-inf")
    send_interval = 1.0 / 20.0
    window = "Pharaoh's Touch - Gesture Service"
    try:
        cv2.namedWindow(window, cv2.WINDOW_NORMAL)
        cv2.resizeWindow(window, 480, 360)
        cv2.moveWindow(window, 30, 80)
        preview_started = time.monotonic()
        preview_on_top = False
        with hands_api.Hands(static_image_mode=False, max_num_hands=1,
                             model_complexity=0,
                             min_detection_confidence=.65,
                             min_tracking_confidence=.55) as hands:
            while True:
                if stop_file and os.path.exists(stop_file): return 0
                ok, frame = camera.read()
                if not ok:
                    print("ERROR: Webcam stopped returning frames.", file=sys.stderr)
                    return 1
                frame = cv2.flip(frame, 1)
                result = hands.process(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
                tracked = result.multi_hand_landmarks or []
                for hand in tracked: mp.solutions.drawing_utils.draw_landmarks(frame, hand, hands_api.HAND_CONNECTIONS)
                landmarks = tracked[0].landmark if tracked else None
                raw_gesture = classifier.classify(landmarks)
                gesture = stable.update(raw_gesture)
                # Do not keep aiming at a moving fingertip while the pinch
                # is being confirmed over its two frames.
                if gesture == Gesture.POINT and raw_gesture != Gesture.POINT:
                    gesture = Gesture.IDLE
                if gesture == Gesture.OPEN_PALM and raw_gesture != Gesture.OPEN_PALM:
                    gesture = Gesture.IDLE
                if raw_gesture == Gesture.PINCH and gesture != Gesture.PINCH:
                    gesture = Gesture.IDLE
                if gesture == Gesture.THUMBS_DOWN and raw_gesture != Gesture.THUMBS_DOWN:
                    gesture = Gesture.IDLE
                now = time.monotonic()
                dx = dy = 0.0
                if tracked:
                    point = tracked[0].landmark[8]
                    sx, sy, dx, dy = pointer_filter.update(point.x, point.y, now)
                else:
                    pointer_filter.lost()
                    pending_dx = pending_dy = 0.0
                name = gesture.value.lower()
                walk = 0.0
                turn = 0.0
                if gesture == Gesture.OPEN_PALM and raw_gesture == Gesture.OPEN_PALM and landmarks:
                    walk = palm_walk.update(landmarks, frame.shape[1], frame.shape[0], now)
                    steer_x = sum(landmarks[i].x for i in (0, 5, 9, 13, 17)) / 5
                    turn = steering.update(steer_x, now)
                    last_palm_time = now
                elif not tracked or now - last_palm_time > .3:
                    palm_walk.reset()
                    steering.reset()
                pending_dx += dx
                pending_dy += dy
                gesture_changed = name != last_sent_gesture
                should_send = gesture_changed or now - last_send_time >= send_interval
                connected = transport.connected if transport else False
                if should_send:
                    message = GestureMessage(
                        gesture=name, x=sx, y=sy, dx=pending_dx, dy=pending_dy,
                        active=bool(tracked), confidence=.9 if tracked else 0, walk=walk,
                        steer_x=steer_x, has_steering=gesture == Gesture.OPEN_PALM and raw_gesture == Gesture.OPEN_PALM,
                        turn=turn, has_turn=True,
                    )
                    connected = transport.send(message) if transport else False
                    pending_dx = pending_dy = 0.0
                    last_sent_gesture, last_send_time = name, now
                    if name != last_logged_gesture or (name != "idle" and now-last_log_time >= .75):
                        states = classifier.finger_states(landmarks) if landmarks else (False,) * 4
                        curls = classifier.curl_scores(landmarks) if landmarks else (0.0,) * 4
                        print(f"[SEND {'OK' if connected else 'FAILED'}] raw={raw_gesture.value} stable={name.upper()} fingers={''.join('1' if s else '0' for s in states)} curls={','.join(f'{c:.2f}' for c in curls)} {json.dumps(asdict(message), separators=(',', ':'))}", flush=True)
                        last_logged_gesture, last_log_time = name, now
                cv2.rectangle(frame, (0,0), (frame.shape[1],66), (25,25,25), -1)
                cv2.putText(frame, f"{name.upper()} | Unity: {'CONNECTED' if connected else 'WAITING'}", (16,41),
                            cv2.FONT_HERSHEY_SIMPLEX, .72, (80,240,120) if connected else (80,180,255), 2)
                if gesture == Gesture.OPEN_PALM:
                    hint = "Hold palm at middle distance" if palm_walk.baseline is None else f"Walk: {walk:+.2f}  |  closer = forward"
                    cv2.putText(frame, hint, (16, frame.shape[0] - 18),
                                cv2.FONT_HERSHEY_SIMPLEX, .55, (80, 240, 120), 2)
                cv2.imshow(window, frame)
                try:
                    if not preview_on_top:
                        cv2.setWindowProperty(window, cv2.WND_PROP_TOPMOST, 1)
                        preview_on_top = True
                    elif preview_started and now - preview_started > 2:
                        cv2.setWindowProperty(window, cv2.WND_PROP_TOPMOST, 0)
                        preview_started = 0
                except cv2.error:
                    preview_on_top = True
                if cv2.waitKey(1) & 0xFF in (ord('q'), ord('Q'), 27): return 0
    finally:
        camera.release()
        cv2.destroyAllWindows()
        if transport:
            transport.close()

if __name__ == "__main__":
    args = parse_args()
    raise SystemExit(run(args.camera, args.host, args.port, args.no_network, args.stop_file))
