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
        [SerializeField] private float rotationGain = 900f;
        [SerializeField] private float zoomGain = 5f;
        [SerializeField, Range(0.05f, 0.5f)] private float targetStabilityTime = 0.08f;
        [SerializeField, Range(0.03f, 0.3f)] private float openPalmSwipeThreshold = 0.09f;
        [SerializeField, Range(0.05f, 1f)] private float openPalmWalkActivationTime = 0.12f;
        [SerializeField, Range(0.01f, 0.15f)] private float openPalmWalkHorizontalTolerance = 0.045f;
        [SerializeField, Range(0.05f, 1f)] private float twoFingerWalkActivationTime = 0.12f;
        [SerializeField, Range(0.01f, 0.15f)] private float twoFingerMovementTolerance = 0.055f;
        [SerializeField] private float avatarTurnGain = 32f;
        private float nextSelection;
        private string currentGesture = "idle";
        private string previousGesture = "idle";
        private string lastAction = "Waiting for gesture";
        private Vector2 pointer = new Vector2(0.5f, 0.5f);
        private Exhibit candidateTarget;
        private Exhibit stableTarget;
        private Exhibit lastPointTarget;
        private float lastPointTime = float.NegativeInfinity, pinchStartedAt;
        private bool pinchHandled;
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
            targetStabilityTime = Mathf.Min(targetStabilityTime, 0.08f);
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
            if (MuseumVisitorMenu.IsOpen)
            {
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
                avatarMotor?.SetMoveIntent(0f);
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
            float palmSteer = palmWalk ? Mathf.Clamp((message.x - .5f) * 2.5f, -1f, 1f) : 0f;
            if (Mathf.Abs(palmSteer) < .16f) palmSteer = 0f;
            if (palmWalk) firstPerson?.SetGestureWalk(walk, palmSteer);
            else firstPerson?.ClearGestureWalk();

            bool pinchStarted = currentGesture == "pinch" && previousGesture != "pinch";
            bool thumbsUpStarted = currentGesture == "thumbs_up" && previousGesture != "thumbs_up";
            bool fistStarted = currentGesture == "closed_fist" && previousGesture != "closed_fist";
            bool canAim = message.active && !interaction.IsInspecting && currentGesture == "point";
            if (canAim)
            {
                UpdateTarget(new Vector2(message.x, 1f - message.y));
                if (stableTarget != null && stableTarget == candidateTarget)
                {
                    lastPointTarget = stableTarget;
                    lastPointTime = Time.unscaledTime;
                }
                else if (candidateTarget == null && Time.unscaledTime - candidateSince >= targetStabilityTime)
                    lastPointTarget = null;
            }

            if (currentGesture != "pinch") pinchHandled = false;
            if (pinchStarted) pinchStartedAt = Time.unscaledTime;
            if (currentGesture == "pinch" && message.active && !pinchHandled && !interaction.IsInspecting
                && Time.unscaledTime - pinchStartedAt <= .7f && Time.unscaledTime >= nextSelection)
            {
                // Pinching shifts the fingertip. Prefer the statue that was just pointed at.
                Exhibit target = Time.unscaledTime - lastPointTime <= 1.2f ? lastPointTarget : null;
                if (target == null || !interaction.CanSelectExhibit(target))
                    target = interaction.FindExhibitFromNormalizedScreenWide(new Vector2(message.x, 1f - message.y));
                if (target != null && interaction.CanSelectExhibit(target))
                {
                    interaction.SelectExhibit(target);
                    if (interaction.IsInspecting && interaction.SelectedExhibit == target)
                    {
                        pinchHandled = true;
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
            if (interaction.IsInspecting && currentGesture == "point" && Mathf.Abs(message.dx) > 0.001f)
            {
                interaction.RotateExhibit(new Vector2(message.dx * rotationGain, 0f));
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
                interaction.ZoomExhibit(-message.dy * zoomGain);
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
                if (previousGesture != "open_palm")
                {
                    openPalmTravel = 0f;
                    openPalmMotion = 0f;
                    openPalmStartedAt = Time.unscaledTime;
                    avatarMotor?.SetWalkIntent(false);
                }
                openPalmMotion = Mathf.Lerp(openPalmMotion, Mathf.Abs(message.dx), 0.45f);
                if (interaction.IsInspecting) openPalmTravel += message.dx;
                if (interaction.IsInspecting && Mathf.Abs(openPalmTravel) >= openPalmSwipeThreshold && Time.unscaledTime >= nextNavigate)
                {
                    int direction = openPalmTravel > 0f ? 1 : -1;
                    if (interaction.NavigateExhibit(direction))
                    {
                        lastAction = direction > 0 ? "Navigated to next artifact" : "Navigated to previous artifact";
                        Debug.Log($"Gesture action: OPEN-PALM SWIPE navigated {(direction > 0 ? "next" : "previous")}");
                    }
                    openPalmTravel = 0f;
                    nextNavigate = Time.unscaledTime + openPalmCooldown;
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
                openPalmTravel = 0f;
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

            if (fistStarted && message.active && Time.unscaledTime >= nextClose)
            {
                interaction.DeselectExhibit();
                ClearTarget();
                lastAction = "Closed information panel and returned to gallery";
                Debug.Log("Gesture action: CLOSED FIST return to gallery");
                nextClose = Time.unscaledTime + openPalmCooldown;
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
                if (!MuseumVisitorMenu.IsOpen && server != null && server.Connected)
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
            float cursorX = Mathf.Clamp01(pointer.x) * Screen.width;
            float cursorY = (1f - Mathf.Clamp01(pointer.y)) * Screen.height;
            GUI.color = new Color(1f, .72f, .2f, .9f);
            GUI.Box(new Rect(cursorX - 8f, cursorY - 8f, 16f, 16f), GUIContent.none);
            GUI.color = Color.white;
        }
    }
}
