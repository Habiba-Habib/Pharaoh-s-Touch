using UnityEngine;

namespace PharaohsTouch
{
    public sealed class MuseumInteractionController : MonoBehaviour
    {
        [SerializeField] private Camera visitorCamera;
        [SerializeField] private ExhibitInputSource inputSource;
        [SerializeField] private MuseumInfoPanel infoPanel;
        [SerializeField] private FirstPersonGalleryController movement;
        [SerializeField] private LayerMask selectionMask = ~0;
        [SerializeField] private float rotationSensitivity = 0.18f;
        [SerializeField] private float zoomSensitivity = 0.004f;
        [SerializeField] private float focusSmoothTime = 0.18f;

        private Exhibit selected;
        private Exhibit mouseHover;
        private GestureTcpServer gestureServer;
        private MuseumInspectionStage inspectionStage;
        private bool fallbackDetails;
        private Vector2 fallbackScroll;
        private GUIStyle fallbackTitle, fallbackBody;
        private Vector3 explorationPosition;
        private Quaternion explorationRotation;
        private float inspectionDistance;
        private float targetDistance;
        private Vector3 cameraVelocity;
        private Vector3 inspectionDirection;
        private string lastSelectionDiagnostic = "No selection test yet";
        private Transform selectionOrigin;
        private float maximumSelectionDistance = float.PositiveInfinity;
        private bool restoreMouseLook;

        public Exhibit SelectedExhibit => selected;
        public Exhibit HoveredExhibit => mouseHover;
        public bool IsInspecting => selected != null;
        public string LastSelectionDiagnostic => lastSelectionDiagnostic;

        public void Configure(Camera camera, ExhibitInputSource source, MuseumInfoPanel panel, FirstPersonGalleryController visitorMovement)
        {
            visitorCamera = camera;
            inputSource = source;
            infoPanel = panel;
            movement = visitorMovement;
            selectionOrigin = visitorMovement != null ? visitorMovement.transform : camera?.transform;
        }

        public void SetActiveVisitor(Camera camera, Transform origin, float interactionRange)
        {
            if (camera == null) return;
            if (IsInspecting) DeselectExhibit();
            visitorCamera = camera;
            selectionOrigin = origin != null ? origin : camera.transform;
            maximumSelectionDistance = interactionRange;
        }

        public bool CanSelectExhibit(Exhibit exhibit)
        {
            if (exhibit == null) return false;
            if (float.IsPositiveInfinity(maximumSelectionDistance) || selectionOrigin == null) return true;
            return Vector3.Distance(selectionOrigin.position, exhibit.FocusPoint) <= maximumSelectionDistance;
        }

        private void Update()
        {
            if (MuseumVisitorMenu.IsOpen) { SetMouseHover(null); return; }
            if (visitorCamera == null || inputSource == null) return;
            if (gestureServer == null) gestureServer = FindFirstObjectByType<GestureTcpServer>();
            var mouse = UnityEngine.InputSystem.Mouse.current;
            Vector2 mousePosition = MuseumVisitorMenu.MouseLookActive
                ? new Vector2(Screen.width / 2f, Screen.height / 2f)
                : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            if (!IsInspecting && (gestureServer == null || !gestureServer.Connected) && mouse != null &&
                !MuseumVisitorMenu.IsPointerOverControls(mousePosition))
                SetMouseHover(FindExhibitFromScreen(mousePosition));
            else SetMouseHover(null);
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) DeselectExhibit();

            if (!IsInspecting && inputSource.TryGetSelectionPosition(out Vector2 position))
            {
                if (!MuseumVisitorMenu.IsPointerOverControls(position) &&
                    !(UnityEngine.EventSystems.EventSystem.current != null &&
                      UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                    SelectFromScreen(position);
            }

            if (!IsInspecting) return;
            Vector2 rotation = inputSource.ReadRotationDelta();
            if (rotation.sqrMagnitude > 0.01f) RotateExhibit(rotation * rotationSensitivity);
            float zoom = inputSource.ReadZoomDelta();
            if (Mathf.Abs(zoom) > 0.01f) ZoomExhibit(zoom * zoomSensitivity);
            if (inputSource.ResetRequestedThisFrame()) ResetExhibitView();
        }

        private void SetMouseHover(Exhibit exhibit)
        {
            if (mouseHover == exhibit) return;
            if (mouseHover != null && mouseHover != selected) mouseHover.SetHighlighted(false);
            mouseHover = exhibit;
            if (mouseHover != null && mouseHover != selected) mouseHover.SetHighlighted(true);
        }

        private Exhibit FindExhibitFromScreen(Vector2 position, bool allowNearby = true)
        {
            if (visitorCamera == null)
            {
                lastSelectionDiagnostic = "Visitor camera reference is missing";
                return null;
            }
            Ray ray = visitorCamera.ScreenPointToRay(position);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f, selectionMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                Exhibit exhibit = hit.collider.GetComponentInParent<Exhibit>();
                if (exhibit == null) continue;
                if (!CanSelectExhibit(exhibit))
                {
                    lastSelectionDiagnostic = $"{exhibit.ArtifactName} is outside the {maximumSelectionDistance:F1} m interaction range";
                    continue;
                }
                lastSelectionDiagnostic = $"Raycast hit: {exhibit.ArtifactName}";
                return exhibit;
            }
            if (!allowNearby) return null;
            Exhibit nearest = null;
            // Webcam pointing is less precise than a mouse. This fallback still
            // requires a visible, in-range exhibit but gives the user a generous
            // target around its focus point.
            float nearestPixels = Mathf.Min(Screen.width, Screen.height) * 0.30f;
            foreach (Exhibit exhibit in FindObjectsByType<Exhibit>(FindObjectsSortMode.None))
            {
                if (!CanSelectExhibit(exhibit)) continue;
                Vector3 screen = visitorCamera.WorldToScreenPoint(exhibit.FocusPoint);
                if (screen.z <= 0f) continue;
                float distance = Vector2.Distance(position, new Vector2(screen.x, screen.y));
                if (distance < nearestPixels) { nearestPixels = distance; nearest = exhibit; }
            }
            lastSelectionDiagnostic = nearest != null
                ? $"Nearest visible exhibit: {nearest.ArtifactName}"
                : "No exhibit under or near pointer";
            return nearest;
        }

        private void SelectFromScreen(Vector2 position)
        {
            Exhibit exhibit = FindExhibitFromScreen(position);
            if (exhibit != null) SelectExhibit(exhibit);
            else DeselectExhibit();
        }

        public Exhibit FindExhibitFromNormalizedScreen(Vector2 normalizedPosition)
        {
            Vector2 clamped = new Vector2(Mathf.Clamp01(normalizedPosition.x), Mathf.Clamp01(normalizedPosition.y));
            return FindExhibitFromScreen(new Vector2(clamped.x * Screen.width, clamped.y * Screen.height));
        }

        public Exhibit FindExhibitUnderPointer(Vector2 normalizedPosition)
        {
            return FindExhibitFromScreen(new Vector2(
                Mathf.Clamp01(normalizedPosition.x) * Screen.width,
                Mathf.Clamp01(normalizedPosition.y) * Screen.height), false);
        }

        /// <summary>
        /// Webcam-friendly selection using the full visible renderer area of an
        /// exhibit rather than only its focus point. This makes a pinch on any
        /// side of the artifact or its case select the intended exhibit.
        /// </summary>
        public Exhibit FindExhibitFromNormalizedScreenWide(Vector2 normalizedPosition)
        {
            if (visitorCamera == null) return null;
            Vector2 point = new Vector2(Mathf.Clamp01(normalizedPosition.x) * Screen.width,
                                        Mathf.Clamp01(normalizedPosition.y) * Screen.height);
            Exhibit best = null;
            float bestScore = float.PositiveInfinity;
            const float padding = 150f;
            foreach (Exhibit exhibit in FindObjectsByType<Exhibit>(FindObjectsSortMode.None))
            {
                if (!CanSelectExhibit(exhibit) || !TryGetScreenRect(exhibit, out Rect rect, out float depth)) continue;
                Rect expanded = new Rect(rect.xMin - padding, rect.yMin - padding,
                    rect.width + padding * 2f, rect.height + padding * 2f);
                float dx = Mathf.Max(expanded.xMin - point.x, 0f, point.x - expanded.xMax);
                float dy = Mathf.Max(expanded.yMin - point.y, 0f, point.y - expanded.yMax);
                float score = dx * dx + dy * dy + depth * 0.01f;
                if (score < bestScore && score <= 360f * 360f)
                {
                    bestScore = score;
                    best = exhibit;
                }
            }
            lastSelectionDiagnostic = best != null
                ? $"Wide gesture target: {best.ArtifactName}"
                : "No in-range exhibit near pinch position";
            return best;
        }

        private bool TryGetScreenRect(Exhibit exhibit, out Rect rect, out float nearestDepth)
        {
            rect = default;
            nearestDepth = float.PositiveInfinity;
            bool found = false;
            foreach (Renderer renderer in exhibit.GetComponentsInChildren<Renderer>(true))
            {
                Bounds bounds = renderer.bounds;
                Vector3 min = bounds.min, max = bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 world = new Vector3((i & 1) == 0 ? min.x : max.x,
                        (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                    Vector3 screen = visitorCamera.WorldToScreenPoint(world);
                    if (screen.z <= 0f) continue;
                    nearestDepth = Mathf.Min(nearestDepth, screen.z);
                    if (!found)
                    {
                        rect = new Rect(screen.x, screen.y, 0f, 0f);
                        found = true;
                    }
                    else
                    {
                        rect.xMin = Mathf.Min(rect.xMin, screen.x);
                        rect.xMax = Mathf.Max(rect.xMax, screen.x);
                        rect.yMin = Mathf.Min(rect.yMin, screen.y);
                        rect.yMax = Mathf.Max(rect.yMax, screen.y);
                    }
                }
            }
            return found;
        }

        public void SelectFromNormalizedScreen(Vector2 normalizedPosition)
        {
            Vector2 clamped = new Vector2(Mathf.Clamp01(normalizedPosition.x), Mathf.Clamp01(normalizedPosition.y));
            SelectFromScreen(new Vector2(clamped.x * Screen.width, clamped.y * Screen.height));
        }

        public void SelectExhibit(Exhibit exhibit)
        {
            if (exhibit == null) { DeselectExhibit(); return; }
            if (!CanSelectExhibit(exhibit))
            {
                lastSelectionDiagnostic = $"{exhibit.ArtifactName} is too far away to select";
                return;
            }
            if (selected == exhibit) return;
            bool wasMouseLook = MuseumVisitorMenu.MouseLookActive;
            if (selected != null) wasMouseLook |= restoreMouseLook;
            DeselectExhibit();
            MuseumVisitorMenu.ReleaseMouseLook();
            restoreMouseLook = wasMouseLook;
            selected = exhibit;
            explorationPosition = visitorCamera.transform.position;
            explorationRotation = visitorCamera.transform.rotation;
            inspectionDistance = Mathf.Clamp(exhibit.InspectionRadius * 3f, 2.2f, 6.5f);
            targetDistance = inspectionDistance;
            Vector3 currentDirection = (visitorCamera.transform.position - exhibit.FocusPoint).normalized;
            inspectionDirection = exhibit.HasPreferredInspectionDirection
                ? exhibit.PreferredInspectionDirection
                : (currentDirection.sqrMagnitude > 0.1f ? currentDirection : Vector3.back);
            selected.SetHighlighted(true);
            if (movement != null) movement.SetInputEnabled(false);
            if (inspectionStage == null) inspectionStage = gameObject.AddComponent<MuseumInspectionStage>();
            if (!inspectionStage.Show(selected, visitorCamera, this))
            {
                Debug.LogWarning("Inspection model unavailable; showing artifact information.");
                fallbackDetails = true;
                fallbackScroll = Vector2.zero;
            }
            infoPanel?.SetInspectionReplacement(true);
        }

        private void OnGUI()
        {
            if (!fallbackDetails || selected == null || MuseumVisitorMenu.IsOpen) return;
            fallbackTitle ??= new GUIStyle(GUI.skin.label) {
                fontSize = 25, fontStyle = FontStyle.Bold, wordWrap = true };
            fallbackTitle.normal.textColor = new Color(1f, .76f, .39f);
            fallbackBody ??= new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            fallbackBody.normal.textColor = Color.white;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1440f, Screen.height / 900f, 1));
            Color color = GUI.color;
            GUI.color = new Color(.045f, .055f, .08f, .98f);
            GUI.DrawTexture(new Rect(875, 150, 510, 590), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(new Rect(900, 175, 450, 65), selected.ArtifactName, fallbackTitle);
            GUI.Label(new Rect(900, 245, 450, 55), selected.HistoricalPeriod, fallbackBody);
            fallbackScroll = GUI.BeginScrollView(new Rect(900, 310, 455, 330), fallbackScroll,
                new Rect(0, 0, 425, 750));
            GUI.Label(new Rect(0, 0, 420, 740), selected.Description + "\n\n" + selected.Significance, fallbackBody);
            GUI.EndScrollView();
            if (GUI.Button(new Rect(900, 665, 220, 48), "Play Audio Guide")) PlaySelectedAudioGuide();
            bool close = GUI.Button(new Rect(1130, 665, 220, 48), "Close");
            GUI.matrix = previous;
            if (close) DeselectExhibit();
        }

        public void SelectFromCollection(Exhibit exhibit)
        {
            float previousRange = maximumSelectionDistance;
            try
            {
                maximumSelectionDistance = float.PositiveInfinity;
                SelectExhibit(exhibit);
            }
            finally { maximumSelectionDistance = previousRange; }
        }

        public void RotateExhibit(Vector2 delta)
        {
            if (inspectionStage != null && inspectionStage.IsActive) inspectionStage.Rotate(delta);
        }

        public Exhibit FindAdjacentExhibit(int direction)
        {
            if (selected == null || direction == 0) return null;
            Exhibit[] exhibits = FindObjectsByType<Exhibit>(FindObjectsSortMode.None);
            System.Array.Sort(exhibits, (a, b) => string.Compare(a.ArtifactName, b.ArtifactName, System.StringComparison.OrdinalIgnoreCase));
            int current = System.Array.IndexOf(exhibits, selected);
            if (current < 0 || exhibits.Length < 2) return null;
            int next = (current + (direction > 0 ? 1 : -1) + exhibits.Length) % exhibits.Length;
            return exhibits[next];
        }

        public bool PlaySelectedAudioGuide()
        {
            return selected != null && MuseumVisitorMenu.PlayGuide(selected);
        }

        public void ZoomExhibit(float amount)
        {
            if (selected == null) return;
            if (inspectionStage != null && inspectionStage.IsActive)
            {
                inspectionStage.Zoom(amount);
                return;
            }
            float minimum = Mathf.Max(selected.InspectionRadius * 1.5f, 1.35f);
            float maximum = Mathf.Max(minimum + 1f, selected.InspectionRadius * 5f);
            targetDistance = Mathf.Clamp(targetDistance - amount, minimum, maximum);
        }

        public void ResetExhibitView()
        {
            if (selected == null) return;
            if (inspectionStage != null && inspectionStage.IsActive)
            {
                inspectionStage.ResetView();
                return;
            }
            selected.ResetRotation();
            targetDistance = Mathf.Clamp(selected.InspectionRadius * 3f, 2.2f, 6.5f);
        }

        public void DeselectExhibit()
        {
            MuseumVisitorMenu.StopGuide();
            fallbackDetails = false;
            if (selected == null) { infoPanel?.ShowNone(); return; }
            if (inspectionStage != null) inspectionStage.Hide();
            infoPanel?.SetInspectionReplacement(false);
            selected.SetHighlighted(false);
            selected = null;
            if (restoreMouseLook) MuseumVisitorMenu.ResumeMouseLook();
            restoreMouseLook = false;
            visitorCamera.transform.SetPositionAndRotation(explorationPosition, explorationRotation);
            if (movement != null) movement.SetInputEnabled(true);
            infoPanel?.ShowNone();
        }

        private void UpdateInspectionCamera()
        {
            Vector3 focus = selected.FocusPoint;
            inspectionDistance = Mathf.Lerp(inspectionDistance, targetDistance, 1f - Mathf.Exp(-10f * Time.deltaTime));
            Vector3 target = focus + inspectionDirection * inspectionDistance;
            visitorCamera.transform.position = Vector3.SmoothDamp(visitorCamera.transform.position, target, ref cameraVelocity, focusSmoothTime);
            visitorCamera.transform.rotation = Quaternion.Slerp(visitorCamera.transform.rotation, Quaternion.LookRotation(focus - visitorCamera.transform.position), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
