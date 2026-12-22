using UnityEngine;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    public sealed class AvatarModeManager : MonoBehaviour
    {
        [Header("Optional feature switch")]
        [SerializeField] private bool avatarModeEnabled;
        [SerializeField] private bool showModeButton = true;
        [Header("Protected original experience")]
        [SerializeField] private Camera originalCamera;
        [SerializeField] private FirstPersonGalleryController originalMovement;
        [Header("Avatar experience")]
        [SerializeField] private GameObject avatarRoot;
        [SerializeField] private Camera avatarCamera;
        [SerializeField] private AvatarGestureMotor avatarMotor;
        [SerializeField] private ThirdPersonCameraRig followCamera;
        [Header("Shared systems")]
        [SerializeField] private MuseumInteractionController interaction;
        [SerializeField] private GestureMuseumBridge gestureBridge;
        [SerializeField, Min(1f)] private float interactionRange = 12f;

        private GUIStyle buttonStyle;
        public bool AvatarModeEnabled => avatarModeEnabled;
        public AvatarGestureMotor AvatarMotor => avatarMotor;
        public Camera ActiveCamera => avatarModeEnabled ? avatarCamera : originalCamera;
        public Transform ActiveVisitor => avatarModeEnabled
            ? (avatarMotor != null ? avatarMotor.transform : null)
            : (originalMovement != null ? originalMovement.transform : null);

        public void PlaceVisitor(Vector3 position, Quaternion rotation)
        {
            Transform person = ActiveVisitor;
            if (person == null) return;
            var controller = person.GetComponent<CharacterController>();
            bool enabledBefore = controller != null && controller.enabled;
            if (controller != null) controller.enabled = false;
            person.SetPositionAndRotation(position, rotation);
            if (controller != null) controller.enabled = enabledBefore;
            if (avatarModeEnabled) avatarMotor?.StopImmediately();
            else originalMovement?.ResetLook();
        }

        public void SetAvatarVisible(bool visible)
        {
            if (avatarMotor == null) return;
            foreach (var renderer in avatarMotor.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = !visible;
        }

        public void Configure(Camera protectedCamera, FirstPersonGalleryController protectedMovement, GameObject visitorAvatar, Camera thirdPersonCamera, AvatarGestureMotor motor, ThirdPersonCameraRig cameraRig, MuseumInteractionController museumInteraction, GestureMuseumBridge bridge)
        {
            originalCamera = protectedCamera;
            originalMovement = protectedMovement;
            avatarRoot = visitorAvatar;
            avatarCamera = thirdPersonCamera;
            avatarMotor = motor;
            followCamera = cameraRig;
            interaction = museumInteraction;
            gestureBridge = bridge;
        }

        private void Awake()
        {
            interactionRange = Mathf.Max(interactionRange, 12f);
            if (interaction == null) interaction = FindFirstObjectByType<MuseumInteractionController>();
            if (gestureBridge == null) gestureBridge = FindFirstObjectByType<GestureMuseumBridge>();
            if (avatarMotor != null && !VisitorHumanoidVisual.Install(avatarMotor))
            {
                Debug.LogWarning("Georg humanoid rig unavailable. Using the procedural visitor.");
                gameObject.AddComponent<VisitorAppearance>().Build(avatarMotor.transform);
            }
            ApplyMode(avatarModeEnabled);
        }

        private void Update()
        {
            if (MuseumVisitorMenu.IsOpen) return;
            if (Keyboard.current?.f8Key.wasPressedThisFrame ?? false) SetAvatarMode(!avatarModeEnabled);
        }

        public void SetAvatarMode(bool enabled)
        {
            if (enabled == avatarModeEnabled) return;
            TransferVisitorPosition(enabled);
            avatarModeEnabled = enabled;
            ApplyMode(enabled);
        }

        private void TransferVisitorPosition(bool toAvatar)
        {
            if (originalMovement == null || avatarMotor == null) return;
            Transform from = toAvatar ? originalMovement.transform : avatarMotor.transform;
            Transform to = toAvatar ? avatarMotor.transform : originalMovement.transform;
            var controller = to.GetComponent<CharacterController>();
            bool wasEnabled = controller != null && controller.enabled;
            if (controller != null) controller.enabled = false;
            to.SetPositionAndRotation(from.position, Quaternion.Euler(0, from.eulerAngles.y, 0));
            if (controller != null) controller.enabled = wasEnabled;
        }

        private void ApplyMode(bool enabled)
        {
            interaction?.DeselectExhibit();
            if (avatarRoot != null) avatarRoot.SetActive(enabled);
            if (originalCamera != null) originalCamera.gameObject.SetActive(!enabled);
            if (avatarCamera != null) avatarCamera.gameObject.SetActive(enabled);
            if (originalMovement != null) originalMovement.enabled = !enabled;
            if (originalMovement != null)
            {
                var controller = originalMovement.GetComponent<CharacterController>();
                if (controller != null) controller.enabled = !enabled;
            }
            if (avatarMotor != null) avatarMotor.SetInputEnabled(enabled);
            if (enabled)
            {
                followCamera?.SnapBehindTarget();
                interaction?.SetActiveVisitor(avatarCamera, avatarMotor != null ? avatarMotor.transform : null, interactionRange);
            }
            else interaction?.SetActiveVisitor(originalCamera, originalMovement != null ? originalMovement.transform : null, float.PositiveInfinity);
            gestureBridge?.SetAvatarMode(this);
            Debug.Log(enabled ? "Avatar Mode enabled." : "Avatar Mode disabled; original museum experience restored.");
        }

        private void OnGUI()
        {
            if (!showModeButton || !MuseumVisitorMenu.ShowDiagnostics || MuseumVisitorMenu.IsOpen) return;
            buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
            string label = avatarModeEnabled ? "AVATAR MODE: ON (F8)" : "AVATAR MODE: OFF (F8)";
            if (GUI.Button(new Rect(Screen.width - 235f, 18f, 215f, 36f), label, buttonStyle))
                SetAvatarMode(!avatarModeEnabled);
        }
    }
}
