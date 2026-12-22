using UnityEngine;

namespace PharaohsTouch
{
    // Shared tuning for both visitor cameras. Values are degrees and seconds.
    public static class GestureMotion
    {
        public const float SteeringDeadZone = .035f;
        public const float TurnDegreesPerSecond = 95f;
        public const float TurnAcceleration = 360f;
        public const float WalkAcceleration = 3f;
        public const float WalkDeceleration = 5f;

        public static float Steer(float x)
        {
            float offset = Mathf.Clamp((x - .5f) * 2f, -1f, 1f);
            float amount = Mathf.InverseLerp(SteeringDeadZone, 1f, Mathf.Abs(offset));
            return Mathf.Sign(offset) * amount * (.75f + .25f * amount);
        }
    }
}
