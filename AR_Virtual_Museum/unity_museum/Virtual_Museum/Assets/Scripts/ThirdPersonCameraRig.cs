using UnityEngine;

namespace PharaohsTouch
{
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private MuseumInteractionController interaction;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.45f, 0f);
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 0.95f, -2.75f);
        [SerializeField] private float positionSharpness = 9f;
        [SerializeField] private float rotationSharpness = 11f;
        [SerializeField] private float collisionRadius = 0.22f;
        [SerializeField] private float collisionPadding = 0.12f;
        [SerializeField] private LayerMask collisionMask = ~0;

        public void Configure(Transform followTarget, MuseumInteractionController museumInteraction)
        {
            target = followTarget;
            interaction = museumInteraction;
        }

        private void LateUpdate()
        {
            if (target == null || (interaction != null && interaction.IsInspecting)) return;
            Vector3 pivot = target.position + target.rotation * pivotOffset;
            Vector3 desired = pivot + target.rotation * followOffset;
            Vector3 direction = desired - pivot;
            float distance = direction.magnitude;
            if (distance > 0.01f)
            {
                RaycastHit[] hits = Physics.SphereCastAll(pivot, collisionRadius, direction / distance, distance, collisionMask, QueryTriggerInteraction.Ignore);
                float permitted = distance;
                foreach (RaycastHit hit in hits)
                {
                    if (hit.transform == target || hit.transform.IsChildOf(target)) continue;
                    permitted = Mathf.Min(permitted, Mathf.Max(0.25f, hit.distance - collisionPadding));
                }
                desired = pivot + direction.normalized * permitted;
            }

            float positionBlend = 1f - Mathf.Exp(-Mathf.Max(positionSharpness, 18f) * Time.deltaTime);
            float rotationBlend = 1f - Mathf.Exp(-Mathf.Max(rotationSharpness, 22f) * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, positionBlend);
            Vector3 lookDirection = pivot - transform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection, Vector3.up), rotationBlend);
        }

        public void SnapBehindTarget()
        {
            if (target == null) return;
            Vector3 pivot = target.position + target.rotation * pivotOffset;
            transform.position = pivot + target.rotation * followOffset;
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        }
    }
}
