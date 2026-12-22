"""Landmark-based static gesture classification.

The classifier consumes the 21 normalized landmarks produced by MediaPipe
Hands. It has no camera or UI dependencies, which keeps it independently
testable and ready for a future UDP transport layer.
"""

from __future__ import annotations

from enum import Enum
from math import acos, degrees, hypot
from typing import Protocol, Sequence


class Landmark(Protocol):
    """Minimum interface required from a MediaPipe landmark."""

    x: float
    y: float


class Gesture(str, Enum):
    """Static gestures exposed by the Python service."""

    PINCH = "PINCH"
    OPEN_PALM = "OPEN_PALM"
    POINT = "POINT"
    TWO_FINGERS = "TWO_FINGERS"
    THUMBS_UP = "THUMBS_UP"
    THUMBS_DOWN = "THUMBS_DOWN"
    CLOSED_FIST = "CLOSED_FIST"
    IDLE = "IDLE"


class GestureClassifier:
    """Classify one hand from MediaPipe's normalized hand landmarks.

    PINCH takes priority over finger poses. The remaining poses use the four
    non-thumb fingers; OPEN_PALM additionally checks that the thumb is spread
    away from the palm. Thresholds are normalized and can be tuned later from
    usability testing without changing the public API.
    """

    _FINGER_CHAINS = ((5, 6, 8), (9, 10, 12), (13, 14, 16), (17, 18, 20))

    def __init__(
        self,
        pinch_threshold: float = 0.105,
        finger_margin: float = 0.012,
        thumb_spread_threshold: float = 0.075,
    ) -> None:
        self.pinch_threshold = pinch_threshold
        self.finger_margin = finger_margin
        self.thumb_spread_threshold = thumb_spread_threshold
        self._pinching = False

    @staticmethod
    def _distance(a: Landmark, b: Landmark) -> float:
        return hypot(a.x - b.x, a.y - b.y)

    @staticmethod
    def _angle(a: Landmark, b: Landmark, c: Landmark) -> float:
        """Orientation-independent angle ABC in degrees."""
        ab = (a.x - b.x, a.y - b.y)
        cb = (c.x - b.x, c.y - b.y)
        denominator = hypot(*ab) * hypot(*cb)
        if denominator < 1e-7:
            return 0.0
        cosine = max(-1.0, min(1.0, (ab[0] * cb[0] + ab[1] * cb[1]) / denominator))
        return degrees(acos(cosine))

    def finger_states(self, landmarks: Sequence[Landmark]) -> tuple[bool, bool, bool, bool]:
        """Return extension states using joint angle and wrist-relative distance.

        Combining both measurements is substantially less sensitive to hand
        rotation than comparing landmark Y coordinates alone.
        """
        wrist = landmarks[0]
        states = []
        for mcp, pip, tip in self._FINGER_CHAINS:
            straight = self._angle(landmarks[mcp], landmarks[pip], landmarks[tip]) > 145.0
            tip_farther = self._distance(wrist, landmarks[tip]) > self._distance(wrist, landmarks[pip]) * 1.08
            states.append(straight and tip_farther)
        return tuple(states)  # type: ignore[return-value]

    def curl_scores(self, landmarks: Sequence[Landmark]) -> tuple[float, float, float, float]:
        """Return 0..1 curl estimates for index through pinky."""
        scores = []
        wrist = landmarks[0]
        for mcp, pip, tip in self._FINGER_CHAINS:
            angle_curl = 1.0 - max(0.0, min(1.0, (self._angle(landmarks[mcp], landmarks[pip], landmarks[tip]) - 65.0) / 95.0))
            distance_ratio = self._distance(wrist, landmarks[tip]) / max(self._distance(wrist, landmarks[mcp]), 1e-5)
            distance_curl = max(0.0, min(1.0, (1.65 - distance_ratio) / 0.65))
            scores.append(angle_curl * 0.65 + distance_curl * 0.35)
        return tuple(scores)  # type: ignore[return-value]

    def classify(self, landmarks: Sequence[Landmark] | None) -> Gesture:
        """Return a gesture for 21 landmarks, or IDLE when no hand is present.

        Raises:
            ValueError: If a non-empty landmark sequence does not contain 21
                points in MediaPipe Hands order.
        """
        if landmarks is None:
            self._pinching = False
            return Gesture.IDLE
        if len(landmarks) != 21:
            raise ValueError("Expected exactly 21 MediaPipe hand landmarks")

        # Scale to the hand so a pinch works at different camera distances.
        # The wider release threshold avoids repeated edges near contact.
        palm_size = max(self._distance(landmarks[5], landmarks[17]),
                        self._distance(landmarks[0], landmarks[9]))
        close = min(self.pinch_threshold, max(.025, palm_size * .38))
        threshold = min(self.pinch_threshold * 1.5, close * 1.65) if self._pinching else close
        index_reaches = self._distance(landmarks[8], landmarks[5]) > palm_size * .38
        self._pinching = index_reaches and self._distance(landmarks[4], landmarks[8]) < threshold
        if self._pinching:
            return Gesture.PINCH

        index, middle, ring, pinky = self.finger_states(landmarks)
        curls = self.curl_scores(landmarks)

        if index and middle and ring and pinky:
            thumb_is_spread = (
                self._distance(landmarks[4], landmarks[5])
                > self.thumb_spread_threshold
            )
            return Gesture.OPEN_PALM if thumb_is_spread else Gesture.IDLE
        if index and middle and not ring and not pinky:
            return Gesture.TWO_FINGERS
        if index and not middle and not ring and not pinky:
            return Gesture.POINT
        # Require all four fingers to be genuinely curled, rather than merely
        # "not extended". The thumb is deliberately permissive because it may
        # rest beside or across the fingers at different camera angles.
        if min(curls) >= 0.52:
            thumb_down = (
                landmarks[4].y > landmarks[3].y + 0.06
                and landmarks[4].y > landmarks[5].y + 0.08
                and self._distance(landmarks[4], landmarks[5]) > 0.10
                and self._distance(landmarks[4], landmarks[17]) > 0.08
            )
            if thumb_down:
                return Gesture.THUMBS_DOWN
            thumb_points_up = (
                landmarks[4].y < landmarks[3].y - 0.06
                and landmarks[4].y < landmarks[5].y - 0.08
            )
            return Gesture.THUMBS_UP if thumb_points_up else Gesture.CLOSED_FIST
        return Gesture.IDLE


def classify_gesture(
    landmarks: Sequence[Landmark] | None,
    classifier: GestureClassifier | None = None,
) -> Gesture:
    """Convenience wrapper for callers that do not retain a classifier."""
    return (classifier or GestureClassifier()).classify(landmarks)
