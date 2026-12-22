using UnityEngine;

namespace PharaohsTouch
{
    public sealed class GestureMuseumBridge : MonoBehaviour
    {
        [SerializeField] private GestureTcpServer server;
        [SerializeField] private MuseumInteractionController interaction;
        [SerializeField] private AvatarModeManager avatarMode;
        private FirstPersonGalleryController firstPerson;
        [SerializeField, Range(0.05f, 1f)] private float selectionCooldown = 0.55f;
        [SerializeField, Range(0.05f, 1f)] private float openPalmCooldown = 0.65f;
        [SerializeField] private float zoomGain = 5f;
        [SerializeField, Range(0.05f, 0.5f)] private float targetStabilityTime = 0.08f;
        [SerializeField, Range(0.03f, 0.3f)] private float openPalmSwipeThreshold = 0.18f;
        [SerializeField, Range(0.1f, 1f)] private float openPalmSwipeSettleTime = 0.25f;
        [SerializeField, Range(0.3f, 2f)] private float openPalmNavigationCooldown = 1.0f;
        [SerializeField, Range(0.05f, 1f)] private float openPalmWalkActivationTime = 0.12f;
        [SerializeField, Range(0.05f, 1f)] private float twoFingerWalkActivationTime = 0.12f;
        [SerializeField, Range(0.01f, 0.15f)] private float twoFingerMovementTolerance = 0.055f;
        private float nextSelection;
        private string currentGesture = "idle";
        private string previousGesture = "idle";
        private string lastAction = "Waiting for gesture";
        private Vector2 pointer = new Vector2(0.5f, 0.5f);
        private Exhibit candidateTarget;
        private Exhibit stableTarget;
        private Exhibit lastPointTarget;
        private float lastPointTime = float.NegativeInfinity;
        private float fistHeldSince = float.NegativeInfinity;
        private bool fistRequiresRelease;
        private float lastPalmAt = float.NegativeInfinity;
        private bool pinchArmed;
        private bool pointerVisible;
        private bool inspectionPinchPending;
        private float inspectionPinchAt = float.NegativeInfinity;
        private float pendingRotation, pendingZoom;
        [SerializeField, Min(1f)] private float rotationDegreesPerScreen = 360f;
        [SerializeField, Min(1f)] private float maximumRotationPerSecond = 240f;
        [SerializeField, Min(.1f)] private float inspectionSmoothing = 12f;
        private float candidateSince;
        private long processedTotal;
        private float nextRotationLog, nextZoomLog, nextNavigate, nextAudio, nextClose;
        private float openPalmTravel;
        private float openPalmMotion;
        private float openPalmStartedAt;
        private float twoFingerStartedAt;
        private float twoFingerMotion;
        private GUIStyle boxStyle, titleStyle, detailStyle;
        public Exhibit TargetExhibit => stableTarget;
        private float lastMessageTime = float.NegativeInfinity;
        public Vector2 PointMotionTotal { get; private set; }
        public Vector2 TwoFingerMotionTotal { get; private set; }
        public Vector2 PalmMotionTotal { get; private set; }
        public float PalmWalkIntent { get; private set; }
        public float PointRotationScale => rotationDegreesPerScreen;
        public bool HasTrackedHand => pointerVisible && server != null && server.Connected &&
            Time.unscaledTime - lastMessageTime < .35f;
        public string DetectedGesture => HasTrackedHand ? currentGesture : "idle";
        public bool InspectionPointerActive => HasTrackedHand && interaction != null && interaction.IsInspecting;
        public Vector2 InspectionPointerPosition => new Vector2(
            Mathf.Clamp01(Mathf.InverseLerp(.12f, .88f, pointer.x)) * 1440f,
            (1f - Mathf.Clamp01(Mathf.InverseLerp(.10f, .90f, pointer.y))) * 900f);

        public bool ConsumeInspectionPinch(Rect target)
        {
            if (!inspectionPinchPending || Time.unscaledTime - inspectionPinchAt > .65f ||
                !target.Contains(InspectionPointerPosition)) return false;
            inspectionPinchPending = false;
            return true;
        }

        public void Configure(GestureTcpServer tcpServer, MuseumInteractionController controller)
        { server = tcpServer; interaction = controller; }

        public void SetAvatarMode(AvatarModeManager manager) => avatarMode = manager;

        private void Awake()
        {
            // The webcam preview is a separate Windows window. Without this,
            // Unity throttles/stops Update while that window has focus, even
            // though the TCP worker continues filling the gesture queue.
            Application.runInBackground = true;
            // Upgrade scenes created before the responsiveness tuning while
            // retaining Inspector configurability for any lower user values.
            rotationDegreesPerScreen = Mathf.Max(rotationDegreesPerScreen, 360f);
            maximumRotationPerSecond = Mathf.Max(maximumRotationPerSecond, 240f);
            targetStabilityTime = Mathf.Min(targetStabilityTime, 0.08f);
            openPalmSwipeThreshold = Mathf.Max(openPalmSwipeThreshold, .18f);
            openPalmSwipeSettleTime = Mathf.Max(openPalmSwipeSettleTime, .25f);
            openPalmNavigationCooldown = Mathf.Max(openPalmNavigationCooldown, 1f);
            openPalmWalkActivationTime = Mathf.Min(openPalmWalkActivationTime, 0.12f);
            twoFingerWalkActivationTime = Mathf.Min(twoFingerWalkActivationTime, 0.12f);
            twoFingerMovementTolerance = Mathf.Max(twoFingerMovementTolerance, 0.055f);
            if (server == null) server = FindFirstObjectByType<GestureTcpServer>();
            if (interaction == null) interaction = FindFirstObjectByType<MuseumInteractionController>();
            if (avatarMode == null) avatarMode = FindFirstObjectByType<AvatarModeManager>(FindObjectsInactive.Include);
            firstPerson = FindFirstObjectByType<FirstPersonGalleryController>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            DrainMessages();
            ApplyInspectionMotion();
        }

        private void ApplyInspectionMotion()
        {
            if (interaction == null || !interaction.IsInspecting || MuseumVisitorMenu.IsOpen)
            {
                pendingRotation = pendingZoom = 0;
                return;
            }
            float blend = 1f - Mathf.Exp(-inspectionSmoothing * Time.unscaledDeltaTime);
            float rotation = Mathf.Clamp(pendingRotation * blend,
                -maximumRotationPerSecond * Time.unscaledDeltaTime, maximumRotationPerSecond * Time.unscaledDeltaTime);
            float zoom = Mathf.Clamp(pendingZoom * blend, -2f * Time.unscaledDeltaTime, 2f * Time.unscaledDeltaTime);
            pendingRotation -= rotation;
            pendingZoom -= zoom;
            interaction.RotateExhibit(new Vector2(rotation, 0));
            if (Mathf.Abs(zoom) > .00001f) interaction.ZoomExhibit(zoom);
        }

        private void DrainMessages()
        {
            if (server == null)
            {
                server = FindFirstObjectByType<GestureTcpServer>();
                return;
            }
            if (interaction == null) interaction = FindFirstObjectByType<MuseumInteractionController>();
            int processed = 0;
            while (processed < 512 && server.TryDequeue(out GestureNetworkMessage message))
            {
                ProcessMessage(message);
                processed++;
                processedTotal++;
            }
        }

        private void ProcessMessage(GestureNetworkMessage message)
        {
            lastMessageTime = Time.unscaledTime;
            pointerVisible = message.active && message.confidence >= .55f;
            if (pointerVisible && currentGesture == message.gesture)
            {
                Vector2 motion = new Vector2(message.dx, message.dy);
                if (message.gesture == "point") PointMotionTotal += motion;
                else if (message.gesture == "two_fingers") TwoFingerMotionTotal += motion;
                else if (message.gesture == "open_palm") PalmMotionTotal += motion;
            }
            PalmWalkIntent = pointerVisible && message.gesture == "open_palm" ? message.walk : 0f;
            if (message.active && message.confidence >= .55f && message.gesture == "thumbs_down")
            {
                MuseumVisitorMenu.StopGuide();
                lastAction = "Audio stopped";
            }
            if (MuseumVisitorMenu.IsOpen)
            {
                fistHeldSince = float.NegativeInfinity;
                MuseumVisitorMenu.HandleHomeGesture(message);
                previousGesture = currentGesture;
                currentGesture = string.IsNullOrWhiteSpace(message.gesture) ? "idle" : message.gesture;
                ClearTarget();
                avatarMode?.AvatarMotor?.StopImmediately();
                firstPerson?.ClearGestureWalk();
                return;
            }
            previousGesture = currentGesture;
            currentGesture = string.IsNullOrWhiteSpace(message.gesture) ? "idle" : message.gesture;
            pointer = new Vector2(message.x, message.y);
            bool avatarExploring = avatarMode != null && avatarMode.AvatarModeEnabled && (interaction == null || !interaction.IsInspecting);
            AvatarGestureMotor avatarMotor = avatarMode != null ? avatarMode.AvatarMotor : null;
            avatarMotor?.ReceiveGestureHeartbeat(message.active && message.confidence >= 0.55f);
            if (message.confidence < 0.55f)
            {
                fistHeldSince = float.NegativeInfinity;
                ClearTarget();
                pendingRotation = pendingZoom = 0f;
                avatarMotor?.SetMoveIntent(0f);
                avatarMotor?.SetTurnIntent(0f);
                firstPerson?.ClearGestureWalk();
                return;
            }
            if (interaction == null)
            {
                lastAction = "Museum interaction controller not found";
                return;
            }

            bool palmWalk = message.active && currentGesture == "open_palm" && !interaction.IsInspecting;
            float walk = palmWalk ? Mathf.Clamp(message.walk, -1f, 1f) : 0f;
            float palmSteer = palmWalk
                ? (message.has_turn ? Mathf.Clamp(message.turn, -1f, 1f) : 0f) : 0f;
            if (palmWalk) firstPerson?.SetGestureWalk(walk, palmSteer);
            else firstPerson?.ClearGestureWalk();

            bool pinchStarted = currentGesture == "pinch" && previousGesture != "pinch";
            bool thumbsUpStarted = currentGesture == "thumbs_up" && previousGesture != "thumbs_up";
            if (pinchStarted && message.active && interaction.IsInspecting)
            {
                inspectionPinchPending = true;
                inspectionPinchAt = Time.unscaledTime;
            }
            bool canAim = message.active && !interaction.IsInspecting && currentGesture == "point";
            if (canAim)
            {
                UpdateTarget(new Vector2(message.x, message.y));
                if (stableTarget != null && stableTarget == candidateTarget
                    && Time.unscaledTime - candidateSince >= targetStabilityTime)
                {
                    lastPointTarget = stableTarget;
                    lastPointTime = Time.unscaledTime;
                    pinchArmed = true;
                }
                else if (candidateTarget == null && Time.unscaledTime - candidateSince >= targetStabilityTime)
                    lastPointTarget = null;
            }

            if (pinchStarted && message.active && !interaction.IsInspecting)
            {
                // Pinching shifts the fingertip. Prefer the statue that was just pointed at.
                Exhibit target = pinchArmed && Time.unscaledTime - lastPointTime <= 1.2f
                    ? lastPointTarget : interaction.FindExhibitUnderPointer(pointer);
                pinchArmed = false;
                if (target != null && Time.unscaledTime >= nextSelection && interaction.CanSelectExhibit(target))
                {
                    interaction.SelectExhibit(target);
                    if (interaction.IsInspecting && interaction.SelectedExhibit == target)
                    {
                        ClearTarget();
                        lastAction = $"Selected {target.ArtifactName}";
                        Debug.Log($"Gesture action: PINCH selected {target.ArtifactName}");
                        nextSelection = Time.unscaledTime + selectionCooldown;
                    }
                }
                else
                {
                    lastAction = "No target — point at an artifact first";
                }
            }
            if (currentGesture != "point") pendingRotation = 0f;
            if (interaction.IsInspecting && currentGesture == "point" && previousGesture == "point" && Mathf.Abs(message.dx) > 0.001f)
            {
                pendingRotation = Mathf.Clamp(pendingRotation + message.dx * rotationDegreesPerScreen, -180f, 180f);
                lastAction = "Rotating selected exhibit";
                if (Time.unscaledTime >= nextRotationLog)
                {
                    Debug.Log($"Gesture action: ROTATE applied dx={message.dx:F4} to {interaction.SelectedExhibit.ArtifactName}");
                    nextRotationLog = Time.unscaledTime + 0.5f;
                }
            }
            else if (!interaction.IsInspecting && currentGesture == "point" && Mathf.Abs(message.dx) > 0.001f)
            {
                // POINT is exclusively an artifact-targeting gesture while
                // exploring. Avatar steering belongs to OPEN PALM.
                lastAction = candidateTarget != null ? $"Pointing at {candidateTarget.ArtifactName}" : "Point at an artifact";
            }
            if (interaction.IsInspecting && currentGesture == "two_fingers" && Mathf.Abs(message.dy) > 0.001f)
            {
                pendingZoom = Mathf.Clamp(pendingZoom + message.dy * zoomGain, -1f, 1f);
                lastAction = "Zooming selected exhibit";
                if (Time.unscaledTime >= nextZoomLog)
                {
                    Debug.Log($"Gesture action: TWO-FINGER ZOOM applied dy={message.dy:F4} to {interaction.SelectedExhibit.ArtifactName}");
                    nextZoomLog = Time.unscaledTime + 0.5f;
                }
            }
            else if (!interaction.IsInspecting && currentGesture == "two_fingers" && Mathf.Abs(message.dy) > 0.001f)
            {
                if (previousGesture != "two_fingers")
                {
                    twoFingerStartedAt = Time.unscaledTime;
                    twoFingerMotion = 0f;
                }
                twoFingerMotion = Mathf.Lerp(twoFingerMotion, Mathf.Abs(message.dy) + Mathf.Abs(message.dx), 0.45f);
            }

            if (currentGesture == "open_palm" && message.active)
            {
                if (Time.unscaledTime - lastPalmAt > .3f)
                {
                    openPalmTravel = 0f;
                    openPalmMotion = 0f;
                    openPalmStartedAt = Time.unscaledTime;
                    avatarMotor?.SetWalkIntent(false);
                }
                lastPalmAt = Time.unscaledTime;
                openPalmMotion = Mathf.Lerp(openPalmMotion, Mathf.Abs(message.dx), 0.45f);
                if (interaction.IsInspecting && Time.unscaledTime - openPalmStartedAt >= openPalmSwipeSettleTime)
                    openPalmTravel += message.dx;
                if (interaction.IsInspecting && openPalmTravel >= openPalmSwipeThreshold && Time.unscaledTime >= nextNavigate)
                {
                    Exhibit adjacent = interaction.FindAdjacentExhibit(1);
                    if (adjacent != null)
                    {
                        ClearTarget();
                        interaction.SelectFromCollection(adjacent);
                        lastAction = "Switched to adjacent artifact";
                    }
                    openPalmTravel = 0f;
                    nextNavigate = Time.unscaledTime + openPalmNavigationCooldown;
                }
                else if (openPalmTravel <= -openPalmSwipeThreshold)
                {
                    // Leftward palm movement is deliberately not a navigation command.
                    openPalmTravel = 0f;
                }
                else if (avatarExploring && avatarMotor != null)
                {
                    avatarMotor.SetMoveIntent(walk);
                    avatarMotor.SetTurnIntent(palmSteer);
                    lastAction = walk > .01f ? "Walking forward" : walk < -.01f
                        ? "Walking backward" : "Hold palm at neutral distance";
                }
            }
            else
            {
                if (Time.unscaledTime - lastPalmAt > .3f) openPalmTravel = 0f;
                openPalmMotion = 0f;
                twoFingerMotion = 0f;
                avatarMotor?.SetMoveIntent(0f);
                avatarMotor?.SetTurnIntent(0f);
            }

            if (thumbsUpStarted && message.active && interaction.IsInspecting && Time.unscaledTime >= nextAudio)
            {
                bool played = interaction.PlaySelectedAudioGuide();
                lastAction = played ? "Playing artifact audio guide" : "No audio guide assigned to selected artifact";
                Debug.Log(played ? "Gesture action: THUMBS UP played audio guide" : "Gesture action: THUMBS UP - audio guide unavailable");
                nextAudio = Time.unscaledTime + 1f;
            }

            if (currentGesture == "closed_fist" && pointerVisible && interaction.IsInspecting)
            {
                if (float.IsNegativeInfinity(fistHeldSince)) fistHeldSince = Time.unscaledTime;
                if (Time.unscaledTime - fistHeldSince >= .55f && MuseumVisitorMenu.IsGuidePlaying)
                {
                    // A downward thumb is easily occluded by the curled fingers
                    // and can momentarily resemble a fist. Never allow that
                    // ambiguity to close the exhibit while narration is active.
                    MuseumVisitorMenu.StopGuide();
                    fistRequiresRelease = true;
                    fistHeldSince = float.PositiveInfinity;
                    lastAction = "Audio stopped - open your hand before using a fist to close";
                    Debug.Log("Gesture safety: fist-like pose stopped audio; release required before close");
                }
                else if (!fistRequiresRelease && Time.unscaledTime - fistHeldSince >= .8f && Time.unscaledTime >= nextClose)
                {
                    interaction.DeselectExhibit();
                    ClearTarget();
                    lastAction = "Closed information panel and returned to gallery";
                    Debug.Log("Gesture action: CLOSED FIST return to gallery");
                    nextClose = Time.unscaledTime + openPalmCooldown;
                    fistHeldSince = float.NegativeInfinity;
                }
            }
            else
            {
                fistHeldSince = float.NegativeInfinity;
                fistRequiresRelease = false;
            }
        }

        private void UpdateTarget(Vector2 normalizedPosition)
        {
            Exhibit found = interaction.FindExhibitFromNormalizedScreen(normalizedPosition);
            if (found != candidateTarget)
            {
                candidateTarget = found;
                candidateSince = Time.unscaledTime;
            }
            if (candidateTarget == stableTarget || Time.unscaledTime - candidateSince < targetStabilityTime) return;

            if (stableTarget != null && stableTarget != interaction.SelectedExhibit)
                stableTarget.SetHighlighted(false);
            stableTarget = candidateTarget;
            if (stableTarget != null)
            {
                stableTarget.SetHighlighted(true);
                lastAction = $"Target: {stableTarget.ArtifactName} — pinch to select";
            }
            else lastAction = "Point at an artifact";
        }

        private void ClearTarget()
        {
            pinchArmed = false;
            if (stableTarget != null && stableTarget != interaction?.SelectedExhibit)
                stableTarget.SetHighlighted(false);
            stableTarget = candidateTarget = null;
            lastPointTarget = null;
            lastPointTime = float.NegativeInfinity;
        }

        private void OnGUI()
        {
            if (interaction != null && interaction.IsInspecting && !MuseumVisitorMenu.ShowDiagnostics) return;
            if (!MuseumVisitorMenu.ShowDiagnostics)
            {
                if (pointerVisible && !MuseumVisitorMenu.IsOpen && server != null && server.Connected)
                {
                    Color previous = GUI.color;
                    GUI.color = new Color(1f, .75f, .25f);
                    GUI.Box(new Rect(Mathf.Clamp01(pointer.x) * Screen.width - 6f,
                        (1f - Mathf.Clamp01(pointer.y)) * Screen.height - 6f, 12f, 12f), GUIContent.none);
                    GUI.color = previous;
                }
                return;
            }
            // IMGUI is visibly running whenever the status panel is drawn. Draining
            // here is a fallback for Editor configurations that throttle Update
            // while the Game view is not focused.
            if (Event.current.type == EventType.Layout) DrainMessages();
            boxStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(14,14,10,10) };
            titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.86f,.68f,.3f) } };
            detailStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = Color.white } };
            Rect panel = new Rect(18, 18, 440, 166); GUI.Box(panel, GUIContent.none, boxStyle);
            bool isConnected = server != null && server.Connected;
            bool isListening = server != null && server.Listening;
            titleStyle.normal.textColor = isConnected ? new Color(.35f, 1f, .45f) : isListening ? new Color(1f, .78f, .2f) : new Color(1f, .3f, .3f);
            string connectionText = isConnected ? "HAND TRACKING CONNECTED" : isListening ? "WAITING FOR PYTHON" : "HAND TRACKING DISCONNECTED";
            GUI.Label(new Rect(32,27,350,22), connectionText, titleStyle);
            string selected = interaction != null && interaction.SelectedExhibit != null ? interaction.SelectedExhibit.ArtifactName : "None";
            string target = stableTarget != null ? stableTarget.ArtifactName : candidateTarget != null ? $"Acquiring {candidateTarget.ArtifactName}" : "None";
            long received = server != null ? server.ReceivedCount : 0;
            int pending = server != null ? server.PendingCount : 0;
            string parsed = server != null ? server.LastParsedGesture : "none";
            string hit = interaction != null ? interaction.LastSelectionDiagnostic : "Interaction controller missing";
            GUI.Label(new Rect(32,51,410,124), $"Received/parsed: {parsed.ToUpperInvariant()}  Rx/Done/Waiting: {received}/{processedTotal}/{pending}\nBridge gesture: {currentGesture.ToUpperInvariant()}\nTarget: {target}\nSelected: {selected}\nHit test: {hit}\nAction: {lastAction}", detailStyle);
            if (!pointerVisible) return;
            float cursorX = Mathf.Clamp01(pointer.x) * Screen.width;
            float cursorY = (1f - Mathf.Clamp01(pointer.y)) * Screen.height;
            GUI.color = new Color(1f, .72f, .2f, .9f);
            GUI.Box(new Rect(cursorX - 8f, cursorY - 8f, 16f, 16f), GUIContent.none);
            GUI.color = Color.white;
        }
    }
}
