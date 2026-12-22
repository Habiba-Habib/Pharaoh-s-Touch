using UnityEngine;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    internal static class GalleryFallRecovery
    {
        public static bool Recover(Transform visitor, CharacterController controller)
        {
            if (visitor.position.y >= -4f || controller == null) return false;
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            visitor.SetPositionAndRotation(new Vector3(0f, .2f, -9.5f), Quaternion.identity);
            controller.enabled = wasEnabled;
            return true;
        }
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonGalleryController : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float gravity = -18f;
        [SerializeField] private float acceleration = 3f;
        private CharacterController controller;
        private Vector3 planarVelocity;
        private float pitch, targetPitch, targetYaw, verticalVelocity;
        private bool inputEnabled = true;
        private float gestureWalk, gestureSteer;
        private float gestureTurnRate;
        private float lastWalkMessage = float.NegativeInfinity;

        public void SetGestureWalk(float walk, float steer)
        {
            gestureWalk = Mathf.Clamp(walk, -1f, 1f);
            gestureSteer = Mathf.Clamp(steer, -1f, 1f);
            lastWalkMessage = Time.unscaledTime;
        }

        public void ClearGestureWalk()
        {
            gestureWalk = gestureSteer = 0f;
            lastWalkMessage = float.NegativeInfinity;
        }

        public void Configure(Camera camera) => viewCamera = camera;

        public void ResetLook()
        {
            if (viewCamera != null) viewCamera.transform.localRotation = Quaternion.identity;
            verticalVelocity = 0f;
            planarVelocity = Vector3.zero;
            SyncLook();
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            SyncLook();
        }

        private void OnEnable() => SyncLook();

        private void SyncLook()
        {
            targetYaw = transform.eulerAngles.y;
            if (viewCamera != null) pitch = targetPitch = Mathf.DeltaAngle(0, viewCamera.transform.localEulerAngles.x);
        }

        private void Update()
        {
            if (GalleryFallRecovery.Recover(transform, controller))
            {
                verticalVelocity = 0f;
                planarVelocity = Vector3.zero;
                SyncLook();
            }
            if (!inputEnabled || MuseumVisitorMenu.IsOpen)
            {
                ClearGestureWalk();
                planarVelocity = Vector3.zero;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Vector2 move = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1;
                if (keyboard.dKey.isPressed) move.x += 1;
                if (keyboard.aKey.isPressed) move.x -= 1;
                float turn = 0;
                if (keyboard.eKey.isPressed || keyboard.rightArrowKey.isPressed) turn += 1;
                if (keyboard.qKey.isPressed || keyboard.leftArrowKey.isPressed) turn -= 1;
                targetYaw += turn * 140f * Time.deltaTime;
            }

            if (mouse != null && (MuseumVisitorMenu.MouseLookActive || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue() * MuseumVisitorMenu.LookSensitivity * .10f;
                targetYaw += delta.x;
                targetPitch = Mathf.Clamp(targetPitch - delta.y * (MuseumVisitorMenu.InvertLook ? -1 : 1), -78f, 78f);
            }
            if (Time.unscaledTime - lastWalkMessage < .35f)
            {
                if (move.sqrMagnitude < .01f) move.y = gestureWalk;
                gestureTurnRate = Mathf.MoveTowards(gestureTurnRate,
                    gestureSteer * GestureMotion.TurnDegreesPerSecond * MuseumVisitorMenu.LookSensitivity, GestureMotion.TurnAcceleration * Time.deltaTime);
            }
            else gestureTurnRate = Mathf.MoveTowards(gestureTurnRate, 0, GestureMotion.TurnAcceleration * Time.deltaTime);
            targetYaw += gestureTurnRate * Time.deltaTime;
            float lookBlend = 1f - Mathf.Exp(-14f * Time.deltaTime);
            float yaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, lookBlend);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            pitch = Mathf.Lerp(pitch, targetPitch, lookBlend);
            if (viewCamera != null) viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

            Vector3 desired = (transform.forward * move.y + transform.right * move.x);
            desired = Vector3.ClampMagnitude(desired, 1f) * Mathf.Min(moveSpeed, 2.4f) * MuseumVisitorMenu.WalkSpeed;
            float rate = desired.sqrMagnitude > planarVelocity.sqrMagnitude
                ? Mathf.Min(acceleration, GestureMotion.WalkAcceleration) : GestureMotion.WalkDeceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, rate * Time.deltaTime);
            if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (enabled) SyncLook();
            else planarVelocity = Vector3.zero;
        }
    }
}
