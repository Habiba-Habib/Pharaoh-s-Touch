"""Dependency-free unit tests for static gesture classification."""

from dataclasses import dataclass
from math import cos, sin
import unittest

from python_gesture_service.gesture_detection import Gesture, GestureClassifier


@dataclass
class Point:
    x: float = 0.5
    y: float = 0.7


def hand(*, extended: tuple[int, ...] = (), thumb=(0.25, 0.55)) -> list[Point]:
    points = [Point() for _ in range(21)]
    points[4] = Point(*thumb)
    points[3] = Point(0.36, 0.48)
    points[5] = Point(0.48, 0.62)
    for tip, pip in ((8, 6), (12, 10), (16, 14), (20, 18)):
        points[pip] = Point(0.5, 0.55)
        points[tip] = Point(0.5, 0.35 if tip in extended else 0.75)
    return points


def rotate(points: list[Point], radians: float) -> list[Point]:
    """Rotate a synthetic hand around its wrist to test orientation tolerance."""
    origin = points[0]
    c, s = cos(radians), sin(radians)
    return [Point(origin.x + (p.x-origin.x)*c - (p.y-origin.y)*s,
                  origin.y + (p.x-origin.x)*s + (p.y-origin.y)*c) for p in points]


class GestureClassifierTests(unittest.TestCase):
    def setUp(self) -> None:
        self.classifier = GestureClassifier()

    def test_no_hand_is_idle(self) -> None:
        self.assertEqual(self.classifier.classify(None), Gesture.IDLE)

    def test_point(self) -> None:
        self.assertEqual(self.classifier.classify(hand(extended=(8,))), Gesture.POINT)

    def test_two_fingers(self) -> None:
        self.assertEqual(
            self.classifier.classify(hand(extended=(8, 12))), Gesture.TWO_FINGERS
        )

    def test_open_palm(self) -> None:
        self.assertEqual(
            self.classifier.classify(hand(extended=(8, 12, 16, 20))),
            Gesture.OPEN_PALM,
        )

    def test_closed_fist(self) -> None:
        self.assertEqual(self.classifier.classify(hand()), Gesture.CLOSED_FIST)

    def test_closed_fist_at_rotated_camera_angle(self) -> None:
        self.assertEqual(self.classifier.classify(rotate(hand(), .65)), Gesture.CLOSED_FIST)

    def test_partially_curled_hand_is_not_closed_fist(self) -> None:
        self.assertNotEqual(
            self.classifier.classify(hand(extended=(8, 12, 16))),
            Gesture.CLOSED_FIST,
        )

    def test_thumbs_up(self) -> None:
        self.assertEqual(
            self.classifier.classify(hand(thumb=(0.34, 0.25))),
            Gesture.THUMBS_UP,
        )

    def test_thumbs_down_requires_curled_fingers(self) -> None:
        self.assertEqual(self.classifier.classify(hand(thumb=(.25, .95))), Gesture.THUMBS_DOWN)
        self.assertNotEqual(self.classifier.classify(hand(extended=(8, 12, 16, 20),
                                                       thumb=(.25, .95))), Gesture.THUMBS_DOWN)
        self.assertEqual(self.classifier.classify(None), Gesture.IDLE)

    def test_pinch_has_priority(self) -> None:
        points = hand(extended=(8,), thumb=(0.5, 0.35))
        self.assertEqual(self.classifier.classify(points), Gesture.PINCH)

    def test_pinch_at_different_sizes_and_angles(self) -> None:
        points = hand(extended=(8,), thumb=(0.51, 0.35))
        for scale in (0.7, 1.0, 1.25):
            for angle in (-0.5, 0.0, 0.5):
                with self.subTest(scale=scale, angle=angle):
                    scaled = [Point(0.5 + (p.x - 0.5) * scale,
                                    0.7 + (p.y - 0.7) * scale) for p in points]
                    classifier = GestureClassifier()
                    self.assertEqual(classifier.classify(rotate(scaled, angle)), Gesture.PINCH)

    def test_pinch_tolerates_small_contact_jitter(self) -> None:
        points = hand(extended=(8,), thumb=(0.5, 0.35))
        for x in (0.5, 0.51, 0.49, 0.52, 0.5):
            points[4] = Point(x, 0.35)
            self.assertEqual(self.classifier.classify(points), Gesture.PINCH)

    def test_pinch_holds_until_release(self) -> None:
        points = hand(extended=(8,), thumb=(0.5, 0.35))
        self.assertEqual(self.classifier.classify(points), Gesture.PINCH)
        points[4] = Point(.55, .35)
        self.assertEqual(self.classifier.classify(points), Gesture.PINCH)
        points[4] = Point(.75, .35)
        self.assertNotEqual(self.classifier.classify(points), Gesture.PINCH)
        points[4] = Point(.55, .35)
        self.assertNotEqual(self.classifier.classify(points), Gesture.PINCH)

    def test_tracking_loss_releases_pinch(self) -> None:
        points = hand(extended=(8,), thumb=(0.5, 0.35))
        self.assertEqual(self.classifier.classify(points), Gesture.PINCH)
        self.classifier.classify(None)
        points[4] = Point(.55, .35)
        self.assertNotEqual(self.classifier.classify(points), Gesture.PINCH)

    def test_invalid_landmark_count(self) -> None:
        with self.assertRaises(ValueError):
            self.classifier.classify([Point()])


if __name__ == "__main__":
    unittest.main()
