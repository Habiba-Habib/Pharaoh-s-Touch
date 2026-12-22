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
        private Vector2 homeScrollOffset;
        private Rect homeScrollBounds;
        private bool homeScrollActive;
        private float homePointerAt = float.NegativeInfinity, homePointAt = float.NegativeInfinity;
        private float homePinchAt = float.NegativeInfinity;
        private float homeLastPinchAt = float.NegativeInfinity;
        private bool homePinchHeld;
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
            if (instance == null || !instance.menuOpen) return;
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
            Vector2 position = new Vector2(
                Mathf.InverseLerp(.20f, .80f, message.x),
                Mathf.InverseLerp(.20f, .80f, message.y));
            position.x = Mathf.Clamp01(position.x);
            position.y = Mathf.Clamp01(position.y);
            float now = Time.unscaledTime;
            if (gesture == "closed_fist" && pendingCollectionExhibit != null)
            {
                CancelPendingCollectionOpen();
                notice = "Opening cancelled.";
            }
            // A brief tracking dip must not turn one held pinch into two clicks.
            if (now - homeLastPinchAt > .20f) homePinchHeld = false;
            if (gesture == "point")
            {
                homePointer = homePoint = position;
                homePointerAt = homePointAt = now;
            }
            else if (gesture == "pinch")
            {
                homePointer = now - homePointAt < .8f ? homePoint : position;
                homePointerAt = now;
                homeLastPinchAt = now;
                if (!homePinchHeld)
                {
                    homePinchHeld = true;
                    homePinchPosition = homePointer;
                    homePinchAt = now;
                    homePinchPending = true;
                }
            }
            else if (gesture == "two_fingers" && page != Page.Welcome)
            {
                scroll.y = Mathf.Max(0f, scroll.y - message.dy * 1100f);
                homePointer = position;
                homePointerAt = now;
            }
            else if (now - homePointerAt > .35f) homePointerAt = float.NegativeInfinity;
            homeGesture = gesture;
        }

        private Vector2 HomeGuiPosition(Vector2 normalized)
        {
            Vector3 pixel = new Vector3(normalized.x * Screen.width, (1f - normalized.y) * Screen.height, 0);
            Vector3 local = GUI.matrix.inverse.MultiplyPoint3x4(pixel);
            return new Vector2(local.x, local.y) + homeScrollOffset;
        }

        private Vector2 BeginMenuScroll(Rect viewport, Vector2 position, Rect content)
        {
            Vector2 result = GUI.BeginScrollView(viewport, position, content);
            homeScrollOffset = result - viewport.position;
            homeScrollBounds = new Rect(result.x, result.y, viewport.width, viewport.height);
            homeScrollActive = true;
            return result;
        }

        private void EndMenuScroll()
        {
            GUI.EndScrollView();
            homeScrollOffset = Vector2.zero;
            homeScrollActive = false;
        }

        private bool HomeHover(Rect r)
        {
            if (menuOpen && Time.unscaledTime - homePointerAt < .35f)
                return HomeHit(r, homePointer);
            return r.Contains(Event.current.mousePosition);
        }

        private bool HomeHit(Rect buttonRect, Vector2 pointerPosition)
        {
            // Allow a small margin for hand-tracking jitter around buttons.
            Rect hit = new Rect(buttonRect.x - 5, buttonRect.y - 5,
                buttonRect.width + 10, buttonRect.height + 10);
            Vector2 local = HomeGuiPosition(pointerPosition);
            return (!homeScrollActive || homeScrollBounds.Contains(local)) && hit.Contains(local);
        }

        private bool HomeClick(Rect r)
        {
            if (!GUI.enabled) return false;
            bool mouseClick = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (menuOpen && Time.unscaledTime >= gestureInputReadyAt && Event.current.type == EventType.Repaint &&
                homePinchPending && Time.unscaledTime - homePinchAt < .75f &&
                HomeHit(r, homePinchPosition))
            {
                homePinchPending = false;
                return true;
            }
            return mouseClick;
        }

        private bool ConsumeGesturePinch(Rect r, out Vector2 position)
        {
            position = Vector2.zero;
            if (!menuOpen || Time.unscaledTime < gestureInputReadyAt ||
                Event.current.type != EventType.Repaint || !homePinchPending ||
                Time.unscaledTime - homePinchAt >= .75f || !HomeHit(r, homePinchPosition)) return false;
            position = HomeGuiPosition(homePinchPosition);
            homePinchPending = false;
            return true;
        }

        private bool GestureButton(Rect r, string text, GUIStyle style)
        {
            bool clicked = GUI.Button(r, text, style);
            if (ConsumeGesturePinch(r, out _)) clicked = true;
            return clicked;
        }

        private bool GestureNavigationButton(Rect r, string text, GUIStyle style)
        {
            bool clicked = GestureButton(r, text, style);
            if (clicked) return true;
            Rect target = new Rect(r.x - 30, r.y - 22, r.width + 60, r.height + 44);
            return ConsumeGesturePinch(target, out _);
        }

        private bool GestureToggle(Rect r, bool value, string text, GUIStyle style)
        {
            bool next = GUI.Toggle(r, value, text, style);
            if (ConsumeGesturePinch(r, out _)) next = !value;
            return next;
        }

        private float GestureSlider(Rect r, float value, float minimum, float maximum)
        {
            float next = GUI.HorizontalSlider(r, value, minimum, maximum);
            Rect target = new Rect(r.x - 10, r.y - 12, r.width + 20, r.height + 24);
            if (ConsumeGesturePinch(target, out Vector2 point))
                next = Mathf.Lerp(minimum, maximum, Mathf.InverseLerp(r.x, r.xMax, point.x));
            return next;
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

            DrawViewChoices(w / 2, h * .28f);
            GUI.Label(new Rect(w / 2 - 180, h * .28f + 63, 360, 24), "Press F8 to switch views during your visit", homeGuide);
            Rect start = new Rect(w / 2 - 92, h * .28f + 90, 184, 44);
            Pill(start, HomeHover(start) ? homeIvory : gold);
            GUI.Label(start, "Start Exploring", homeStart);
            if (HomeClick(start)) { BeginWalk(); return; }
            string[] titles = { "Explore Collection", "Listen to Audio Guide", "Learn More", "Gesture Help" };
            string[] captions = { "Discover ancient artifacts", "Hear the stories", "About the experience", "Learn the hand controls" };
            string[] symbols = { "Home Temple", "Home Audio", "Home Info", "Home Point" };
            Page[] destinations = { Page.Collection, Page.Audio, Page.About, Page.Gestures };
            // Keep all four cards in the middle of the reachable camera area.
            float gap = 12, cardHeight = 86;
            float cardWidth = Mathf.Min(280, (w - inset * 2 - gap) / 2);
            float total = cardWidth * 2 + gap;
            float cardY = h * .28f + 148;
            for (int i = 0; i < titles.Length; i++)
            {
                Rect card = new Rect((w - total) / 2 + (i % 2) * (cardWidth + gap),
                    cardY + (i / 2) * (cardHeight + gap), cardWidth, cardHeight);
                bool hover = HomeHover(card);
                Pill(card, new Color(gold.r, gold.g, gold.b, hover ? .95f : .48f));
                Pill(new Rect(card.x + 1, card.y + 1, card.width - 2, card.height - 2),
                    hover ? new Color(.12f, .105f, .085f, 1) : new Color(.035f, .045f, .065f, 1));
                GUI.DrawTexture(new Rect(card.center.x - 12, card.y + 5, 24, 24),
                    IconTexture(symbols[i]), ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(card.x + 5, card.y + 29, card.width - 10, 30), titles[i], homeCardTitle);
                GUI.Label(new Rect(card.x + 5, card.y + 57, card.width - 10, 23), captions[i], homeCardText);
                if (HomeClick(card))
                {
                    OpenPage(destinations[i]);
                    return;
                }
            }

            float guideWidth = Mathf.Min(620, w - inset * 2);
            Rect guide = new Rect((w - guideWidth) / 2, h * .28f + 340, guideWidth, 43);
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
