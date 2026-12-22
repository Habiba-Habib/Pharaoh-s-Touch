using UnityEngine;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class AvatarGestureMotor : MonoBehaviour
    {
        [SerializeField] private float maximumSpeed = 2.25f;
        [SerializeField] private float acceleration = 8.5f;
        [SerializeField] private float deceleration = 11f;
        [SerializeField] private float turnDegreesPerSecond = 150f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float trackingLossTimeout = 0.38f;

        private CharacterController controller;
        private MuseumInteractionController interaction;
        private TemporaryAvatarVisualAnimator visualAnimator;
        private float currentSpeed;
        private float verticalVelocity;
        private float turnInput;
        private float moveIntent;
        private float blockedTimer;
        private float lastGestureMessageTime = float.NegativeInfinity;
        private bool inputEnabled;

        public float NormalizedSpeed => maximumSpeed > 0.01f ? currentSpeed / maximumSpeed : 0f;
        public bool IsWalking => Mathf.Abs(currentSpeed) > 0.05f;

        public void Configure(MuseumInteractionController museumInteraction, TemporaryAvatarVisualAnimator animator)
        {
            interaction = museumInteraction;
            visualAnimator = animator;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (interaction == null) interaction = FindFirstObjectByType<MuseumInteractionController>();
            if (visualAnimator == null) visualAnimator = GetComponentInChildren<TemporaryAvatarVisualAnimator>(true);
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled) StopImmediately();
        }

        public void ReceiveGestureHeartbeat(bool handTracked)
        {
            lastGestureMessageTime = Time.unscaledTime;
            if (!handTracked) SetWalkIntent(false);
        }

        public void SetWalkIntent(bool requested)
        {
            SetMoveIntent(requested ? 1f : 0f);
        }

        public void SetMoveIntent(float direction)
        {
            moveIntent = inputEnabled && (interaction == null || !interaction.IsInspecting)
                ? Mathf.Clamp(direction, -1f, 1f) : 0f;
        }

        public void AddTurnInput(float normalizedAmount)
        {
            if (!inputEnabled || (interaction != null && interaction.IsInspecting)) return;
            turnInput = Mathf.Clamp(turnInput + normalizedAmount, -1f, 1f);
        }

        public void SetTurnIntent(float normalizedAmount)
        {
            if (!inputEnabled || (interaction != null && interaction.IsInspecting)) return;
            turnInput = Mathf.Clamp(normalizedAmount, -1f, 1f);
        }

        public void StopImmediately()
        {
            moveIntent = 0f;
            currentSpeed = 0f;
            turnInput = 0f;
            visualAnimator?.SetMovement(0f);
        }

        private void Update()
        {
            if (GalleryFallRecovery.Recover(transform, controller))
            {
                verticalVelocity = 0f;
                StopImmediately();
            }
            if (MuseumVisitorMenu.IsOpen) { StopImmediately(); return; }
            bool trackingFresh = Time.unscaledTime - lastGestureMessageTime <= trackingLossTimeout;
            Keyboard keyboard = Keyboard.current;
            float keyboardMove = 0f, keyboardTurn = 0f;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) keyboardMove += 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) keyboardMove -= 1;
                if (keyboard.aKey.isPressed || keyboard.qKey.isPressed || keyboard.leftArrowKey.isPressed) keyboardTurn -= 1;
                if (keyboard.dKey.isPressed || keyboard.eKey.isPressed || keyboard.rightArrowKey.isPressed) keyboardTurn += 1;
            }
            float mouseTurn = MuseumVisitorMenu.MouseLookActive && Mouse.current != null
                ? Mouse.current.delta.ReadValue().x * .10f * MuseumVisitorMenu.LookSensitivity : 0f;
            bool canMove = inputEnabled && (interaction == null || !interaction.IsInspecting);
            float intent = keyboardMove != 0 ? keyboardMove : trackingFresh ? moveIntent : 0f;
            float turn = keyboardTurn != 0 ? keyboardTurn : trackingFresh ? turnInput : 0f;
            float targetSpeed = canMove ? maximumSpeed * MuseumVisitorMenu.WalkSpeed * intent : 0f;
            float rate = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed) ? acceleration : deceleration;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.deltaTime);

            if (canMove)
                transform.Rotate(0f, turn * turnDegreesPerSecond * Time.deltaTime + mouseTurn, 0f, Space.World);
            turnInput = Mathf.MoveTowards(turnInput, 0f, 5f * Time.deltaTime);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = transform.forward * currentSpeed + Vector3.up * verticalVelocity;
            CollisionFlags collision = controller.Move(velocity * Time.deltaTime);
            if ((collision & CollisionFlags.Sides) != 0 && Mathf.Abs(currentSpeed) > 0.05f)
            {
                blockedTimer += Time.deltaTime;
                if (blockedTimer > 0.12f) currentSpeed = 0f;
            }
            else blockedTimer = 0f;
            visualAnimator?.SetMovement(NormalizedSpeed);
        }
    }
}
