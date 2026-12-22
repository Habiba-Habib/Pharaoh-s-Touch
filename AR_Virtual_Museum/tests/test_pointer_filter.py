import unittest
from python_gesture_service.pointer_filter import PointerFilter


class PointerFilterTests(unittest.TestCase):
    def test_up_and_right_in_screen_coordinates(self):
        pointer = PointerFilter()
        x, y, dx, dy = pointer.update(.5, .5, 0)
        self.assertEqual((x, y, dx, dy), (.5, .5, 0, 0))
        x, y, dx, dy = pointer.update(.7, .3, .05)
        self.assertGreater(x, .5)
        self.assertGreater(y, .5)
        self.assertGreater(dx, 0)
        self.assertGreater(dy, 0)
        _, _, _, dy = pointer.update(.7, .8, .1)
        self.assertLess(dy, 0)

    def test_dead_zone_and_reacquisition(self):
        pointer = PointerFilter()
        pointer.update(.4, .5, 0)
        self.assertEqual(pointer.update(.401, .5, .05)[2:], (0, 0))
        pointer.reset()
        self.assertEqual(pointer.update(.9, .1, .1)[2:], (0, 0))
        self.assertEqual(pointer.update(.1, .9, 1)[2:], (0, 0))

    def test_large_steps_are_limited(self):
        pointer = PointerFilter(max_step=.04)
        pointer.update(.1, .9, 0)
        _, _, dx, dy = pointer.update(.9, .1, .1)
        self.assertLessEqual((dx * dx + dy * dy) ** .5, .040001)

    def test_lost_tracking_glides_to_new_position(self):
        pointer = PointerFilter(max_step=.04)
        pointer.update(.2, .8, 0)
        pointer.lost()
        self.assertEqual(pointer.update(.9, .1, 1), (.2, 1. - .8, 0., 0.))
        _, _, dx, dy = pointer.update(.9, .1, 1.05)
        self.assertLessEqual((dx * dx + dy * dy) ** .5, .040001)


if __name__ == "__main__":
    unittest.main()
