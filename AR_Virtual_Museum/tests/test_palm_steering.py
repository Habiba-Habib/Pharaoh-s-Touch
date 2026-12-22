import unittest

from python_gesture_service.palm_steering import PalmSteering


class PalmSteeringTests(unittest.TestCase):
    def test_stationary_off_center_and_jitter_do_not_turn(self):
        steering = PalmSteering()
        for i in range(100):
            self.assertEqual(steering.update(.8 + (.004 if i % 2 else -.004), i / 30), 0)

    def test_turns_in_direction_of_motion_and_stops(self):
        steering = PalmSteering()
        steering.update(.5, 0)
        self.assertGreater(steering.update(.58, .05), 0)
        for i in range(2, 40):
            turn = steering.update(.58, i * .05)
        self.assertEqual(turn, 0)
        self.assertLess(steering.update(.48, 2), 0)

    def test_tracking_recovery_does_not_turn(self):
        steering = PalmSteering()
        steering.update(.2, 0)
        self.assertEqual(steering.update(.9, 1), 0)


if __name__ == "__main__":
    unittest.main()
