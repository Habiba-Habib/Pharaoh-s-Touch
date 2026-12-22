using UnityEngine;

namespace PharaohsTouch
{
    public sealed partial class MuseumVisitorMenu
    {
        private Camera homeCamera, previousCamera;
        private Canvas homeHiddenCanvas;
        private bool homeViewActive, previousCameraEnabled, canvasWasEnabled;
        private float homeOpenedAt;
        private Vector2 homePointer, homePoint, homePinchPosition;
        private float homePointerAt = float.NegativeInfinity, homePointAt = float.NegativeInfinity;
        private float homePinchAt = float.NegativeInfinity;
        private string homeGesture = "idle";
        private bool homePinchPending;
        private Texture2D homeShade;
        private Font homeSerif;
        private GUIStyle homeTitle, homeSubtitle, homeBrand, homeNav, homeCardTitle, homeCardText, homeGuide, homeStart;
        private readonly Color homeIvory = new Color(.96f, .89f, .75f);
        private readonly Color homeDark = new Color(.025f, .035f, .052f, .91f);

        // The welcome view uses the gallery's live geometry and lighting.
        // The visitor camera remains in place so returning to the gallery preserves its position.
        private void UpdateHomeView(bool show)
        {
            if (show == homeViewActive) return;
            if (!show) { RestoreVisitorView(); return; }
            previousCamera = avatarMode != null ? avatarMode.ActiveCamera : Camera.main;
            if (previousCamera == null) return;
            if (homeCamera == null)
            {
                var cameraObject = new GameObject("Pharaoh's Touch - Welcome Camera");
                cameraObject.transform.SetParent(transform, false);
                homeCamera = cameraObject.AddComponent<Camera>();
                homeCamera.enabled = false;
            }
            homeCamera.CopyFrom(previousCamera);
            Vector3 exteriorView = new Vector3(0, 3.05f, -22.6f);
            homeCamera.transform.SetPositionAndRotation(exteriorView,
                Quaternion.LookRotation(new Vector3(0, 3.6f, -13.15f) - exteriorView));
            homeCamera.fieldOfView = 68f;
            homeCamera.rect = new Rect(0, 0, 1, 1);
            homeCamera.targetTexture = null;
            previousCameraEnabled = previousCamera.enabled;
            previousCamera.enabled = false;
            var info = FindFirstObjectByType<MuseumInfoPanel>();
            homeHiddenCanvas = info != null ? info.GetComponent<Canvas>() : null;
            if (homeHiddenCanvas != null)
            {
                canvasWasEnabled = homeHiddenCanvas.enabled;
                homeHiddenCanvas.enabled = false;
            }
            homeCamera.enabled = true;
            avatarMode?.SetAvatarVisible(false);
            homeViewActive = true;
            homeOpenedAt = Time.unscaledTime;
        }

        private void RestoreVisitorView()
        {
            if (homeCamera != null) homeCamera.enabled = false;
            avatarMode?.SetAvatarVisible(true);
            if (previousCamera != null) previousCamera.enabled = previousCameraEnabled;
            if (homeHiddenCanvas != null) homeHiddenCanvas.enabled = canvasWasEnabled;
            previousCamera = null;
            homeHiddenCanvas = null;
            homeViewActive = false;
        }

        private void ReleaseHomeView()
        {
            if (homeViewActive) RestoreVisitorView();
            if (homeShade != null) Destroy(homeShade);
            if (homeSerif != null) Destroy(homeSerif);
        }

        private void HomeStyles()
        {
            ChromeStyles();
            if (homeTitle != null) return;
            homeSerif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 44);
            homeTitle = new GUIStyle(GUI.skin.label) {
                font = homeSerif, fontSize = 43, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            homeTitle.normal.textColor = homeIvory;
            homeSubtitle = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter };
            homeSubtitle.normal.textColor = gold;
            homeStart = new GUIStyle(homeSubtitle) { fontStyle = FontStyle.Bold };
            homeStart.normal.textColor = new Color(.07f, .06f, .045f);
            homeBrand = new GUIStyle(homeTitle) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
            homeNav = new GUIStyle(homeSubtitle) { fontSize = 16 };
            homeNav.normal.textColor = homeIvory;
            homeCardTitle = new GUIStyle(homeTitle) { fontSize = 23, alignment = TextAnchor.MiddleCenter };
            homeCardText = new GUIStyle(homeSubtitle) { fontSize = 16 };
            homeCardText.normal.textColor = new Color(.84f, .81f, .74f);
            homeGuide = new GUIStyle(homeCardText) { fontSize = 14 };
            homeShade = new Texture2D(128, 128, TextureFormat.RGBA32, false) {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var colors = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float v = (y + .5f) / 128f;
                float edge = Mathf.Abs((x + .5f) / 64f - 1);
                float top = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, v));
                float bottom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.43f, 0, v));
                colors[y * 128 + x] = new Color(.018f, .025f, .04f,
                    Mathf.Clamp01(.18f * top + .23f * bottom + .10f * edge * edge));
            }
            homeShade.SetPixels(colors);
            homeShade.Apply();
        }

        public static void HandleHomeGesture(GestureNetworkMessage message)
        {
            if (instance == null || !instance.menuOpen || instance.page == Page.Practice) return;
            instance.ReceiveHomeGesture(message);
        }

        private void ResetHomeGesture()
        {
            homeGesture = "idle";
            homePinchPending = false;
            homePointerAt = homePointAt = homePinchAt = float.NegativeInfinity;
        }

        private void ReceiveHomeGesture(GestureNetworkMessage message)
        {
            if (message == null || !message.active || message.confidence < .55f)
            {
                ResetHomeGesture();
                return;
            }
            string gesture = message.gesture ?? "idle";
            Vector2 position = new Vector2(Mathf.Clamp01(message.x), Mathf.Clamp01(message.y));
            float now = Time.unscaledTime;
            if (gesture == "point")
            {
                homePointer = homePoint = position;
                homePointerAt = homePointAt = now;
            }
            else if (gesture == "pinch")
            {
                homePointer = now - homePointAt < .8f ? homePoint : position;
                homePointerAt = now;
                if (homeGesture != "pinch")
                {
                    homePinchPosition = homePointer;
                    homePinchAt = now;
                    homePinchPending = true;
                }
            }
            else if (now - homePointerAt > .35f) homePointerAt = float.NegativeInfinity;
            homeGesture = gesture;
        }

        private Vector2 HomeGuiPosition(Vector2 normalized)
        {
            Vector3 pixel = new Vector3(normalized.x * Screen.width, (1f - normalized.y) * Screen.height, 0);
            Vector3 local = GUI.matrix.inverse.MultiplyPoint3x4(pixel);
            return new Vector2(local.x, local.y);
        }

        private bool HomeHover(Rect r)
        {
            if (menuOpen && Time.unscaledTime - homePointerAt < .35f)
                return r.Contains(HomeGuiPosition(homePointer));
            return r.Contains(Event.current.mousePosition);
        }

        private bool HomeClick(Rect r)
        {
            bool mouseClick = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (menuOpen && Event.current.type == EventType.Repaint &&
                homePinchPending && Time.unscaledTime - homePinchAt < .5f &&
                r.Contains(HomeGuiPosition(homePinchPosition)))
            {
                homePinchPending = false;
                return true;
            }
            return mouseClick;
        }

        private void DrawHomePointer()
        {
            if (Time.unscaledTime - homePointerAt < .35f)
            {
                Vector2 p = HomeGuiPosition(homePointer);
                Pill(new Rect(p.x - 10, p.y - 10, 20, 20), gold);
                Pill(new Rect(p.x - 7, p.y - 7, 14, 14), ink);
                Fill(new Rect(p.x - 3, p.y - 1, 6, 2), gold);
                GUI.Label(new Rect(p.x + 13, p.y - 15, 125, 28),
                    homeGesture == "pinch" ? "Pinch" : "Point", homeGuide);
            }
        }

        private void SetViewMode(bool thirdPerson)
        {
            if (avatarMode == null || avatarMode.AvatarModeEnabled == thirdPerson) return;
            bool restoreHome = homeViewActive;
            if (restoreHome) RestoreVisitorView();
            avatarMode.SetAvatarMode(thirdPerson);
            if (restoreHome) UpdateHomeView(true);
        }

        private void DrawViewChoices(float centerX, float y)
        {
            HomeStyles();
            if (avatarMode == null) return;
            GUI.Label(new Rect(centerX - 150, y, 300, 23), "VIEW MODE", homeGuide);
            for (int i = 0; i < 2; i++)
            {
                bool thirdPerson = i == 1;
                bool selected = avatarMode.AvatarModeEnabled == thirdPerson;
                Rect choice = new Rect(centerX - 154 + i * 156, y + 26, 152, 36);
                Pill(choice, selected ? gold : pageLine);
                Pill(new Rect(choice.x + 1, choice.y + 1, choice.width - 2, choice.height - 2),
                    selected ? new Color(.18f, .13f, .075f, 1) : pagePanel);
                GUI.Label(choice, thirdPerson ? "Third person" : "First person", homeGuide);
                if (HomeClick(choice) && !selected) SetViewMode(thirdPerson);
            }
        }

        private void DrawHomeScreen()
        {
            HomeStyles();
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            bool narrow = aspect < 1.35f;
            float scale = narrow
                ? Mathf.Min(Screen.width / 900f, Screen.height / 1050f)
                : Mathf.Min(Screen.width / 1100f, Screen.height / 760f);
            scale = Mathf.Max(.01f, scale);
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            // Dim only the welcome view. Starting restores the gallery camera.
            float dim = Mathf.SmoothStep(.30f, .48f,
                Mathf.Clamp01((Time.unscaledTime - homeOpenedAt) / .7f));
            Fill(new Rect(0, 0, w, h), new Color(.015f, .02f, .035f, dim));
            GUI.DrawTexture(new Rect(0, 0, w, h), homeShade, ScaleMode.StretchToFill, true);
            float inset = Mathf.Clamp(w * .035f, 24, 65);
            float titleY = narrow ? 96 : 81;
            GUI.Label(new Rect(25, titleY, w - 50, 58), "Welcome to Pharaoh's Touch", homeTitle);
            GUI.Label(new Rect(25, titleY + 58, w - 50, 31), "Explore. Discover. Experience.", homeSubtitle);
            Fill(new Rect(w / 2 - 36, titleY + 96, 72, 1), new Color(gold.r, gold.g, gold.b, .8f));

            DrawViewChoices(w / 2, titleY + 105);
            GUI.Label(new Rect(w / 2 - 180, titleY + 169, 360, 24), "Press F8 to switch views during your visit", homeGuide);
            Rect start = new Rect(w / 2 - 92, titleY + 195, 184, 44);
            Pill(start, HomeHover(start) ? homeIvory : gold);
            GUI.Label(start, "Start Exploring", homeStart);
            if (HomeClick(start)) { BeginWalk(); return; }
            string[] titles = { "Explore Collection", "Listen to Audio Guide", "Learn More", "Gesture Help" };
            string[] captions = { "Discover ancient artifacts", "Hear the stories", "About the experience", "Learn the hand controls" };
            string[] symbols = { "Home Temple", "Home Audio", "Home Info", "Home Point" };
            Page[] destinations = { Page.Collection, Page.Audio, Page.About, Page.Gestures };
            float gap = 16, cardHeight = 122;
            float cardWidth = Mathf.Min(270, (w - inset * 2 - gap * 3) / 4);
            float total = cardWidth * 4 + gap * 3;
            float cardY = h - 205;
            for (int i = 0; i < titles.Length; i++)
            {
                Rect card = new Rect((w - total) / 2 + i * (cardWidth + gap), cardY, cardWidth, cardHeight);
                bool hover = HomeHover(card);
                Pill(card, new Color(gold.r, gold.g, gold.b, hover ? .95f : .48f));
                Pill(new Rect(card.x + 1, card.y + 1, card.width - 2, card.height - 2),
                    hover ? new Color(.12f, .105f, .085f, 1) : new Color(.035f, .045f, .065f, 1));
                GUI.DrawTexture(new Rect(card.center.x - 16, card.y + 9, 32, 32),
                    IconTexture(symbols[i]), ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(card.x + 5, card.y + 43, card.width - 10, 35), titles[i], homeCardTitle);
                GUI.Label(new Rect(card.x + 5, card.y + 78, card.width - 10, 27), captions[i], homeCardText);
                if (HomeClick(card)) OpenPage(destinations[i]);
            }

            float guideWidth = Mathf.Min(620, w - inset * 2);
            Rect guide = new Rect((w - guideWidth) / 2, h - 65, guideWidth, 43);
            Pill(guide, new Color(.56f, .42f, .23f, .56f));
            Pill(new Rect(guide.x + 1, guide.y + 1, guide.width - 2, guide.height - 2), homeDark);
            string[] hints = { "Point to Select", "Pinch to Open", "Rotate & Zoom" };
            string[] hintIcons = { "Home Point", "Home Pinch", "Home Rotate" };
            for (int i = 0; i < 3; i++)
            {
                float x = guide.x + i * guide.width / 3;
                if (i > 0) Fill(new Rect(x, guide.y + 10, 1, 23), new Color(gold.r, gold.g, gold.b, .35f));
                GUI.DrawTexture(new Rect(x + 15, guide.y + 9, 24, 24), IconTexture(hintIcons[i]), ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(x + 40, guide.y + 3, guide.width / 3 - 44, 37), hints[i], homeGuide);
            }
            if (HomeClick(guide)) OpenPage(Page.Gestures);
            if (menuOpen && page == Page.Welcome) DrawHomePointer();
        }
    }
}
