"""Estimate forward/backward walking from apparent open-palm size."""
from math import exp, hypot, log, sqrt


class PalmWalk:
    def __init__(self, calibration_seconds=0.3, dead_zone=0.065, full_speed=0.24):
        self.calibration_seconds = calibration_seconds
        self.dead_zone = dead_zone
        self.full_speed = full_speed
        self.reset()

    def reset(self):
        self.started = self.last_time = self.baseline = self.filtered = None
        self.samples = []

    def update(self, landmarks, width, height, now):
        if landmarks is None or len(landmarks) < 21 or width <= 0 or height <= 0:
            self.reset()
            return 0.0
        aspect = width / height

        def distance(a, b):
            return hypot((landmarks[a].x - landmarks[b].x) * aspect,
                         landmarks[a].y - landmarks[b].y)

        # Palm joints are less affected by finger articulation than fingertips.
        size = sqrt(distance(0, 9) * distance(5, 17))
        if size < 0.015:
            self.reset()
            return 0.0
        if self.started is None:
            self.started = self.last_time = now
            self.filtered = size
        dt = max(0.0, min(0.2, now - self.last_time))
        self.last_time = now
        self.filtered += (size - self.filtered) * (1.0 - exp(-dt / 0.08))
        if self.baseline is None:
            self.samples.append(self.filtered)
            if now - self.started < self.calibration_seconds or len(self.samples) < 3:
                return 0.0
            self.baseline = sum(self.samples) / len(self.samples)
        change = log(self.filtered / self.baseline)
        magnitude = max(0.0, abs(change) - self.dead_zone)
        speed = min(1.0, magnitude / (self.full_speed - self.dead_zone))
        return speed if change > 0 else -speed
