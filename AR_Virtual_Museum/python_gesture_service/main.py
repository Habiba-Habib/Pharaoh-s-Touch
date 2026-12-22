"""Webcam gesture service and TCP client for Pharaoh's Touch."""
from __future__ import annotations
import argparse, json, os, sys, time, types
from dataclasses import asdict
from collections import deque

# MediaPipe imports its optional audio task package even though this service
# only uses hand tracking. On some Windows machines PortAudio blocks forever
# while sounddevice initializes. Supplying the unused interface prevents that
# driver initialization without changing any webcam or gesture behaviour.
_sounddevice_stub = types.ModuleType("sounddevice")
_sounddevice_stub.InputStream = object
sys.modules["sounddevice"] = _sounddevice_stub

import cv2, mediapipe as mp
try:
    from .gesture_detection import Gesture, GestureClassifier
    from .tcp_client import GestureMessage, GestureTcpClient
    from .palm_walk import PalmWalk
except ImportError:
    from gesture_detection import Gesture, GestureClassifier
    from tcp_client import GestureMessage, GestureTcpClient
    from palm_walk import PalmWalk

class StableGesture:
    """Gesture voting with extra fist activation and release hysteresis."""
    def __init__(self, frames=3, fist_frames=5, fist_release_frames=3):
        self.history, self.value = deque(maxlen=max(frames, fist_frames)), Gesture.IDLE
        self.frames, self.fist_frames, self.fist_release_frames = frames, fist_frames, fist_release_frames
    def update(self, value):
        self.history.append(value)
        # Pinch and two-finger movement are interaction/movement gestures where
        # responsiveness matters. Two agreeing frames still reject a one-frame
        # classification spike while removing roughly 50 ms of latency.
        required = 2 if value in (Gesture.PINCH, Gesture.TWO_FINGERS, Gesture.OPEN_PALM) else self.frames
        if value == Gesture.CLOSED_FIST:
            required = self.fist_frames
        if self.value == Gesture.CLOSED_FIST and value != Gesture.CLOSED_FIST:
            required = self.fist_release_frames
        if len(self.history) >= required and all(item == value for item in list(self.history)[-required:]):
            self.value = value
        return self.value

def parse_args():
    p = argparse.ArgumentParser(description="Track hands and control the Unity museum")
    p.add_argument("--camera", type=int, default=0); p.add_argument("--host", default="127.0.0.1")
    p.add_argument("--port", type=int, default=5055); p.add_argument("--no-network", action="store_true")
    p.add_argument("--stop-file", help=argparse.SUPPRESS)
    return p.parse_args()

def run(camera_index=0, host="127.0.0.1", port=5055, no_network=False, stop_file=None):
    hands_api, classifier, stable = mp.solutions.hands, GestureClassifier(), StableGesture()
    palm_walk = PalmWalk()
    transport = None if no_network else GestureTcpClient(host, port)
    camera = cv2.VideoCapture(camera_index, cv2.CAP_DSHOW)
    if not camera.isOpened(): print(f"ERROR: Could not open webcam {camera_index}", file=sys.stderr); return 1
    # Keep latency low on typical Windows laptops. Gesture recognition does not
    # need a high-resolution camera feed, and a one-frame buffer avoids acting
    # on stale frames when Unity is rendering at the same time.
    camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
    camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
    camera.set(cv2.CAP_PROP_FPS, 30)
    camera.set(cv2.CAP_PROP_BUFFERSIZE, 1)
    sx = sy = .5; previous_x = previous_y = None
    last_logged_gesture, last_log_time = None, 0.0
    last_sent_gesture, last_send_time = None, 0.0
    pending_dx = pending_dy = 0.0
    send_interval = 1.0 / 20.0
    try:
        with hands_api.Hands(static_image_mode=False, max_num_hands=1,
                             model_complexity=0,
                             min_detection_confidence=.65,
                             min_tracking_confidence=.55) as hands:
            while True:
                if stop_file and os.path.exists(stop_file): return 0
                ok, frame = camera.read()
                if not ok: return 1
                frame = cv2.flip(frame, 1)
                result = hands.process(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
                tracked = result.multi_hand_landmarks or []
                for hand in tracked: mp.solutions.drawing_utils.draw_landmarks(frame, hand, hands_api.HAND_CONNECTIONS)
                landmarks = tracked[0].landmark if tracked else None
                raw_gesture = classifier.classify(landmarks)
                gesture = stable.update(raw_gesture)
                dx = dy = 0.0
                if tracked:
                    # Index fingertip is the on-screen pointer used by pinch selection.
                    point = tracked[0].landmark[8]; sx = sx*.62 + point.x*.38; sy = sy*.62 + point.y*.38
                    if previous_x is not None and abs(sx-previous_x) < .12: dx = sx-previous_x
                    if previous_y is not None and abs(sy-previous_y) < .12: dy = sy-previous_y
                    previous_x, previous_y = sx, sy
                else: previous_x = previous_y = None
                name = gesture.value.lower()
                now = time.monotonic()
                walk = 0.0
                if gesture == Gesture.OPEN_PALM and landmarks:
                    walk = palm_walk.update(landmarks, frame.shape[1], frame.shape[0], now)
                else:
                    palm_walk.reset()
                pending_dx += dx
                pending_dy += dy
                gesture_changed = name != last_sent_gesture
                should_send = gesture_changed or now - last_send_time >= send_interval
                connected = transport.connected if transport else False
                if should_send:
                    message = GestureMessage(
                        gesture=name, x=sx, y=sy, dx=pending_dx, dy=pending_dy,
                        active=bool(tracked), confidence=.9 if tracked else 0, walk=walk,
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
                cv2.imshow("Pharaoh's Touch - Gesture Service", frame)
                if cv2.waitKey(1) & 0xFF in (ord('q'), ord('Q'), 27): return 0
    finally:
        camera.release(); cv2.destroyAllWindows()
        if transport: transport.close()

if __name__ == "__main__":
    a=parse_args(); raise SystemExit(run(a.camera,a.host,a.port,a.no_network,a.stop_file))
