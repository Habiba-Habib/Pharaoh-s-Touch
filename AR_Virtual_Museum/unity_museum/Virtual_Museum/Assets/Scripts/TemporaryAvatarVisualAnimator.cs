using UnityEngine;

namespace PharaohsTouch
{
    /// <summary>
    /// Procedural idle/walk motion for the temporary humanoid visitor. Replace the
    /// visual child with a licensed rigged model later; movement and camera code remain unchanged.
    /// </summary>
    public sealed class TemporaryAvatarVisualAnimator : MonoBehaviour
    {
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform torso;
        [SerializeField] private float walkFrequency = 7f;
        [SerializeField] private float limbSwing = 27f;
        [SerializeField] private float idleBreathing = 0.012f;
        private float movement;
        private float phase;
        private Vector3 torsoBaseScale = Vector3.one;

        public void Configure(Transform leftArmTransform, Transform rightArmTransform, Transform leftLegTransform, Transform rightLegTransform, Transform torsoTransform)
        {
            leftArm = leftArmTransform;
            rightArm = rightArmTransform;
            leftLeg = leftLegTransform;
            rightLeg = rightLegTransform;
            torso = torsoTransform;
            if (torso != null) torsoBaseScale = torso.localScale;
        }

        private void Awake()
        {
            if (torso != null) torsoBaseScale = torso.localScale;
        }

        public void SetMovement(float normalizedSpeed) => movement = Mathf.Clamp(normalizedSpeed, -1f, 1f);

        private void LateUpdate()
        {
            float magnitude = Mathf.Abs(movement);
            phase += Time.deltaTime * Mathf.Lerp(1.4f, walkFrequency, magnitude);
            float swing = Mathf.Sin(phase) * limbSwing * movement;
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (torso != null)
            {
                float breathe = 1f + Mathf.Sin(phase * 0.65f) * idleBreathing;
                torso.localScale = Vector3.Scale(torsoBaseScale, new Vector3(breathe, breathe, 1f));
            }
        }
    }
}
