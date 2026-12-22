import unittest
from types import SimpleNamespace

from python_gesture_service.palm_walk import PalmWalk


def hand(scale=1.0):
    points = [SimpleNamespace(x=.5, y=.5) for _ in range(21)]
    for index, x, y in ((0, .5, .7), (9, .5, .45), (5, .35, .48), (17, .68, .5)):
        points[index] = SimpleNamespace(x=.5 + (x - .5) * scale,
                                        y=.5 + (y - .5) * scale)
    return points


class PalmWalkTests(unittest.TestCase):
    def test_calibrates_and_moves_in_both_directions(self):
        control = PalmWalk()
        for frame in range(15):
            self.assertEqual(control.update(hand(), 640, 480, frame / 20), 0)
        for frame in range(15, 35):
            forward = control.update(hand(1.4), 640, 480, frame / 20)
        self.assertGreater(forward, 0)
        for frame in range(35, 55):
            backward = control.update(hand(.7), 640, 480, frame / 20)
        self.assertLess(backward, 0)
        for frame in range(55, 75):
            neutral = control.update(hand(), 640, 480, frame / 20)
        self.assertEqual(neutral, 0)

    def test_tracking_loss_requires_recalibration(self):
        control = PalmWalk()
        for frame in range(15):
            control.update(hand(), 640, 480, frame / 20)
        self.assertIsNotNone(control.baseline)
        self.assertEqual(control.update(None, 640, 480, 1), 0)
        self.assertIsNone(control.baseline)
        self.assertEqual(control.update(hand(1.4), 640, 480, 1.1), 0)


if __name__ == "__main__":
    unittest.main()
