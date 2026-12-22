"""Turn from deliberate lateral palm movement, with a quiet stationary hand."""
from math import exp


class PalmSteering:
    def __init__(self, dead_zone=.014, smoothing=.09, full_speed=1.0):
        self.dead_zone = dead_zone
        self.smoothing = smoothing
        self.full_speed = full_speed
        self.reset()

    def reset(self):
        self.anchor = self.last_time = None
        self.velocity = 0.0

    def update(self, x, now):
        if self.last_time is None or now - self.last_time > .3:
            self.anchor, self.last_time = x, now
            self.velocity = 0.0
            return 0.0
        dt = max(.001, min(.1, now - self.last_time))
        self.last_time = now
        offset = x - self.anchor
        movement = max(0.0, abs(offset) - self.dead_zone)
        movement = movement if offset > 0 else -movement
        self.anchor += movement
        self.velocity += (movement / dt - self.velocity) * (1 - exp(-dt / self.smoothing))
        if abs(self.velocity) < .045:
            return 0.0
        return max(-1.0, min(1.0, self.velocity / self.full_speed))
