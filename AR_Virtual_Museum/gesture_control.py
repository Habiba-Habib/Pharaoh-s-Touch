
import cv2
import mediapipe as mp
import numpy as np
import math
import time

# ---------- SETTINGS ----------
CAMERA_INDEX = 0
PINCH_THRESHOLD = 0.055
SWIPE_DISTANCE = 0.18
SWIPE_COOLDOWN = 1.0

ARTIFACTS = [
    ("PHARAOH MASK", (0, 190, 255)),
    ("PYRAMID", (70, 200, 220)),
    ("ANCIENT VASE", (190, 130, 255))
]

mp_hands = mp.solutions.hands
mp_draw = mp.solutions.drawing_utils

cap = cv2.VideoCapture(CAMERA_INDEX, cv2.CAP_DSHOW)

if not cap.isOpened():
    raise RuntimeError("Cannot open webcam")

artifact_index = 0
center_x, center_y = 320, 240
rotation = 0.0
scale = 1.0

dragging = False
drag_offset = (0, 0)

previous_x = None
previous_y = None
swipe_start = None
last_swipe = 0
previous_mode = None


# ---------- HELPER FUNCTIONS ----------

def distance(a, b):
    return math.hypot(a.x - b.x, a.y - b.y)


def finger_up(points, tip, pip):
    return points[tip].y < points[pip].y - 0.025


def detect_mode(points):
    thumb_index = distance(points[4], points[8])

    index = finger_up(points, 8, 6)
    middle = finger_up(points, 12, 10)
    ring = finger_up(points, 16, 14)
    pinky = finger_up(points, 20, 18)

    if thumb_index < PINCH_THRESHOLD:
        return "PINCH"

    if index and middle and ring and pinky:
        return "SWIPE"

    if index and middle and not ring and not pinky:
        return "ZOOM"

    if index and not middle and not ring and not pinky:
        return "ROTATE"

    return "IDLE"


def draw_artifact(frame, x, y, angle, size, index):
    name, color = ARTIFACTS[index]

    # Transparent image for rotation and scaling
    canvas = np.zeros((240, 240, 4), dtype=np.uint8)

    b, g, r = color

    if index == 0:
        # Stylized pharaoh mask
        cv2.ellipse(canvas, (120, 115), (60, 85),
                    0, 0, 360, (b, g, r, 255), -1)
        cv2.rectangle(canvas, (85, 20), (155, 65),
                      (b, g, r, 255), -1)
        cv2.circle(canvas, (98, 110), 8,
                   (30, 30, 30, 255), -1)
        cv2.circle(canvas, (142, 110), 8,
                   (30, 30, 30, 255), -1)
        cv2.line(canvas, (120, 120), (120, 155),
                 (30, 30, 30, 255), 4)
        cv2.ellipse(canvas, (120, 167), (20, 7),
                    0, 0, 180, (30, 30, 30, 255), 3)

    elif index == 1:
        # Stylized pyramid
        triangle = np.array([
            [120, 25], [30, 195], [210, 195]
        ], np.int32)
        cv2.fillPoly(canvas, [triangle],
                     (b, g, r, 255))
        cv2.line(canvas, (120, 25), (120, 195),
                 (70, 80, 120, 255), 3)

    else:
        # Stylized ancient vase
        vase = np.array([
            [85, 35], [155, 35],
            [145, 70], [175, 105],
            [165, 180], [145, 205],
            [95, 205], [75, 180],
            [65, 105], [95, 70]
        ], np.int32)
        cv2.fillPoly(canvas, [vase],
                     (b, g, r, 255))
        cv2.ellipse(canvas, (120, 35), (35, 9),
                    0, 0, 360, (30, 30, 30, 255), 3)

    # Rotate and resize the artifact
    matrix = cv2.getRotationMatrix2D(
        (120, 120), angle, size
    )

    transformed = cv2.warpAffine(
        canvas, matrix, (240, 240)
    )

    # Alpha composite onto the camera frame
    h, w = frame.shape[:2]
    x1, y1 = int(x - 120), int(y - 120)
    x2, y2 = x1 + 240, y1 + 240

    left = max(0, x1)
    top = max(0, y1)
    right = min(w, x2)
    bottom = min(h, y2)

    if right <= left or bottom <= top:
        return

    cropped = transformed[
        top - y1:bottom - y1,
        left - x1:right - x1
    ]

    alpha = cropped[:, :, 3:4] / 255.0
    background = frame[top:bottom, left:right]

    blended = (
        cropped[:, :, :3] * alpha
        + background * (1 - alpha)
    )

    frame[top:bottom, left:right] = blended.astype(
        np.uint8
    )


# ---------- MAIN APPLICATION ----------

with mp_hands.Hands(
    max_num_hands=1,
    min_detection_confidence=0.7,
    min_tracking_confidence=0.6
) as hands:

    while True:
        success, frame = cap.read()
        if not success:
            break

        frame = cv2.flip(frame, 1)
        height, width = frame.shape[:2]

        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        results = hands.process(rgb)

        mode = "NO HAND"

        if results.multi_hand_landmarks:
            hand = results.multi_hand_landmarks[0]
            points = hand.landmark

            mp_draw.draw_landmarks(
                frame, hand, mp_hands.HAND_CONNECTIONS
            )

            mode = detect_mode(points)

            index_x = int(points[8].x * width)
            index_y = int(points[8].y * height)

            # Reset gesture history when changing modes
            if mode != previous_mode:
                previous_x = index_x
                previous_y = index_y
                swipe_start = points[9].x
                dragging = False

            # PINCH: Grab and move
            if mode == "PINCH":
                if not dragging:
                    near = math.hypot(
                        index_x - center_x,
                        index_y - center_y
                    ) < 90 * scale

                    if near:
                        dragging = True
                        drag_offset = (
                            center_x - index_x,
                            center_y - index_y
                        )

                if dragging:
                    center_x = index_x + drag_offset[0]
                    center_y = index_y + drag_offset[1]

            # ROTATE: Index finger movement
            elif mode == "ROTATE":
                if previous_x is not None:
                    dx = index_x - previous_x
                    if abs(dx) < 80:
                        rotation += dx * 0.8

            # ZOOM: Two fingers moving vertically
            elif mode == "ZOOM":
                if previous_y is not None:
                    dy = previous_y - index_y
                    if abs(dy) < 80:
                        scale += dy * 0.005
                        scale = max(0.4, min(1.4, scale))

            # SWIPE: Open palm moves horizontally
            elif mode == "SWIPE":
                palm_x = points[9].x

                if swipe_start is not None:
                    movement = palm_x - swipe_start

                    if (
                        abs(movement) > SWIPE_DISTANCE
                        and time.time() - last_swipe
                        > SWIPE_COOLDOWN
                    ):
                        if movement < 0:
                            artifact_index = (
                                artifact_index + 1
                            ) % len(ARTIFACTS)
                        else:
                            artifact_index = (
                                artifact_index - 1
                            ) % len(ARTIFACTS)

                        last_swipe = time.time()
                        swipe_start = palm_x

            previous_x = index_x
            previous_y = index_y
            previous_mode = mode

        else:
            previous_x = None
            previous_y = None
            swipe_start = None
            previous_mode = None
            dragging = False

        # Keep artifact within visible camera area
        center_x = max(0, min(width - 1, center_x))
        center_y = max(0, min(height - 1, center_y))

        draw_artifact(
            frame,
            center_x,
            center_y,
            rotation,
            scale,
            artifact_index
        )

        # UI
        cv2.rectangle(
            frame, (0, 0), (width, 105),
            (30, 30, 30), -1
        )

        cv2.putText(
            frame, "AR VIRTUAL MUSEUM",
            (15, 30),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.8, (255, 255, 255), 2
        )

        cv2.putText(
            frame, "Artifact: " + ARTIFACTS[artifact_index][0],
            (15, 60),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.6, (0, 220, 255), 2
        )

        cv2.putText(
            frame, "Gesture: " + mode,
            (15, 90),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.6, (100, 255, 100), 2
        )

        cv2.putText(
            frame,
            "Pinch: Move | Index: Rotate | Two: Zoom",
            (10, height - 40),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.45, (255, 255, 255), 1
        )

        cv2.putText(
            frame,
            "Open palm: Swipe | R: Reset | Q: Quit",
            (10, height - 15),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.45, (255, 255, 255), 1
        )

        cv2.imshow("Gesture Controlled Museum", frame)

        key = cv2.waitKey(1) & 0xFF

        if key == ord("q"):
            break

        if key == ord("r"):
            center_x = width // 2
            center_y = height // 2
            rotation = 0
            scale = 1.0
            dragging = False

cap.release()
cv2.destroyAllWindows()
