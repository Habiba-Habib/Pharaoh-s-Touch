"""Mirrored camera landmarks to smooth bottom-left-origin screen coordinates."""
from math import exp, hypot


class PointerFilter:
    def __init__(self, time_constant=0.065, dead_zone=0.003, max_step=0.06):
        self.time_constant = time_constant
        self.dead_zone = dead_zone
        self.max_step = max_step
        self.reset()

    def reset(self):
        self.position = None
        self.last_time = None

    def lost(self):
        # Retain the last position for a bounded glide on reacquisition.
        self.last_time = None

    def update(self, x, camera_y, now):
        target = (max(0., min(1., x)), max(0., min(1., 1. - camera_y)))
        if self.position is None:
            self.position, self.last_time = target, now
            return target[0], target[1], 0., 0.
        if self.last_time is None or now - self.last_time > .3:
            self.last_time = now
            return *self.position, 0., 0.
        dt = max(0., min(.1, now - self.last_time))
        self.last_time = now
        dx, dy = target[0] - self.position[0], target[1] - self.position[1]
        distance = hypot(dx, dy)
        if distance <= self.dead_zone:
            return *self.position, 0., 0.
        gain = min(1. - exp(-dt / self.time_constant), self.max_step / distance)
        dx, dy = dx * gain, dy * gain
        self.position = self.position[0] + dx, self.position[1] + dy
        return *self.position, dx, dy
