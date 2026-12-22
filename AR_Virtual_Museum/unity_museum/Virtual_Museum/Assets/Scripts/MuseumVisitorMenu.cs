using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PharaohsTouch
{
    // Visitor-facing navigation. Created only for the gallery scene.
    public sealed partial class MuseumVisitorMenu : MonoBehaviour
    {
        private enum Page { Welcome, Gestures, Collection, Audio, About, Settings, Practice }
        private static MuseumVisitorMenu instance;
        public static bool IsOpen => instance != null && instance.menuOpen;
        public static bool MouseLookActive => !IsOpen && Cursor.lockState == CursorLockMode.Locked;
        public static float WalkSpeed { get; private set; } = 1f;
        public static float LookSensitivity { get; private set; } = 1f;
        public static bool InvertLook { get; private set; }
        public static bool ShowDiagnostics { get; private set; }
        public static bool IsPointerOverControls(Vector2 screenPosition)
        {
            if (MouseLookActive) return false;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 900f);
            if (scale <= 0) return false;
            float x = screenPosition.x / scale;
            float y = (Screen.height - screenPosition.y) / scale;
            float w = Screen.width / scale;
            return (x >= 22 && x <= 308 || x >= w - 280 && x <= w - 20)
                && y >= Screen.height / scale - 56;
        }
        private bool menuOpen = true;
        private bool visitStarted;
        private Page page = Page.Welcome;
        private MuseumInteractionController interaction;
        private GestureTcpServer gestureServer;
        private GestureMuseumBridge gestureBridge;
        private AvatarModeManager avatarMode;
        private Exhibit[] exhibits = Array.Empty<Exhibit>();
        private AudioSource player;
        private MuseumCardPreviews cardPreviews;
        private Exhibit playingExhibit;
        public static bool IsGuidePlaying => instance != null && instance.player != null && instance.player.isPlaying;
        private Exhibit pendingCollectionExhibit;
        private float pendingCollectionOpenAt = float.PositiveInfinity;
        private const float CollectionGestureDelay = 3f;
        private Vector2 scroll;
        private string notice = "";
        private float gestureInputReadyAt;
        private const float GesturePageTransitionDelay = 2f;
        private int selectedGesture;
        private GUIStyle heading, body, small, button;
        private GUIStyle roundStyle;
        private Texture2D roundedTexture;
        private readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        private readonly Color gold = new Color(.88f, .68f, .34f);
        private readonly Color ink = new Color(.035f, .045f, .065f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().name != "TutankhamunGallery" || instance != null) return;
            new GameObject("Museum Visitor Menu").AddComponent<MuseumVisitorMenu>();
        }

        private void Awake()
        {
            instance = this;
            interaction = FindFirstObjectByType<MuseumInteractionController>();
            gestureServer = FindFirstObjectByType<GestureTcpServer>();
            gestureBridge = FindFirstObjectByType<GestureMuseumBridge>();
            avatarMode = FindFirstObjectByType<AvatarModeManager>();
            FindFirstObjectByType<MuseumInfoPanel>()?.SetGalleryHudMargins();
            WalkSpeed = PlayerPrefs.GetFloat("Museum.WalkSpeed", 1f);
            LookSensitivity = PlayerPrefs.GetFloat("Museum.LookSensitivity", 1f);
            InvertLook = PlayerPrefs.GetInt("Museum.InvertLook", 0) != 0;
            ShowDiagnostics = PlayerPrefs.GetInt("Museum.Diagnostics", 0) != 0;
            AudioListener.volume = PlayerPrefs.GetFloat("Museum.Volume", 1f);
            SetMouseLook(false);
            exhibits = FindObjectsByType<Exhibit>(FindObjectsSortMode.None)
                .OrderBy(item => item.ArtifactName, StringComparer.OrdinalIgnoreCase).ToArray();
            player = gameObject.AddComponent<AudioSource>();
            player.playOnAwake = false;
            player.spatialBlend = 0f;
            cardPreviews = gameObject.AddComponent<MuseumCardPreviews>();
        }

        private void OnDestroy()
        {
            SetMouseLook(false);
            ReleaseHomeView();
            if (roundedTexture != null) Destroy(roundedTexture);
            foreach (Texture2D icon in icons.Values) Destroy(icon);
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (menuOpen && page == Page.Practice) UpdateGesturePractice();
            UpdatePendingCollectionOpen();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false)
            {
                if (menuOpen && page == Page.Practice) { OpenPage(Page.Gestures); return; }
                if (MouseLookActive) SetMouseLook(false);
                else if (!menuOpen && (interaction == null || !interaction.IsInspecting)) OpenPage(Page.Welcome);
            }
            if (Keyboard.current?.hKey.wasPressedThisFrame ?? false)
            {
                if (menuOpen) CloseMenu();
                else OpenPage(Page.Gestures);
            }
        }

        private void LateUpdate() => UpdateHomeView(menuOpen && page == Page.Welcome);

        private void OpenPage(Page target)
        {
            CancelPendingCollectionOpen();
            ResetHomeGesture();
            gestureInputReadyAt = Time.unscaledTime + GesturePageTransitionDelay;
            SetMouseLook(false);
            if (target == Page.Welcome && interaction != null && interaction.IsInspecting)
                interaction.DeselectExhibit();
            page = target;
            menuOpen = true;
            scroll = Vector2.zero;
            notice = "";
            StopGuide();
            if (target == Page.Collection || target == Page.Audio || target == Page.About)
                cardPreviews?.Prepare(exhibits);
        }

        private void CloseMenu()
        {
            CancelPendingCollectionOpen();
            ResetHomeGesture();
            menuOpen = false;
            notice = "";
        }

        private void ScheduleCollectionOpen(Exhibit exhibit)
        {
            pendingCollectionExhibit = exhibit;
            pendingCollectionOpenAt = Time.unscaledTime + CollectionGestureDelay;
            notice = "Selection received.";
        }

        private void CancelPendingCollectionOpen()
        {
            pendingCollectionExhibit = null;
            pendingCollectionOpenAt = float.PositiveInfinity;
        }

        private void UpdatePendingCollectionOpen()
        {
            if (pendingCollectionExhibit == null) return;
            if (!menuOpen || page != Page.Collection)
            {
                CancelPendingCollectionOpen();
                return;
            }
            float remaining = pendingCollectionOpenAt - Time.unscaledTime;
            if (remaining > 0f)
            {
                notice = "Selection received.";
                return;
            }
            Exhibit selected = pendingCollectionExhibit;
            CancelPendingCollectionOpen();
            CloseMenu();
            interaction?.SelectFromCollection(selected);
        }

        private void BeginWalk()
        {
            if (!visitStarted)
            {
                visitStarted = true;
                if (avatarMode != null)
                    avatarMode.PlaceVisitor(new Vector3(0, .15f, -20.8f), Quaternion.identity);
                else
                {
                    var movement = FindFirstObjectByType<FirstPersonGalleryController>();
                    if (movement != null)
                    {
                        var controller = movement.GetComponent<CharacterController>();
                        if (controller != null) controller.enabled = false;
                        movement.transform.SetPositionAndRotation(new Vector3(0, .15f, -20.8f), Quaternion.identity);
                        if (controller != null) controller.enabled = true;
                        movement.ResetLook();
                    }
                }
            }
            CloseMenu();
            SetMouseLook(true);
        }

        private static void SetMouseLook(bool enabled)
        {
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        public static void ReleaseMouseLook() => SetMouseLook(false);
        public static void ResumeMouseLook()
        {
            if (!IsOpen && Application.isFocused) SetMouseLook(true);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SetMouseLook(false);
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat("Museum.WalkSpeed", WalkSpeed);
            PlayerPrefs.SetFloat("Museum.LookSensitivity", LookSensitivity);
            PlayerPrefs.SetInt("Museum.InvertLook", InvertLook ? 1 : 0);
            PlayerPrefs.SetInt("Museum.Diagnostics", ShowDiagnostics ? 1 : 0);
            PlayerPrefs.SetFloat("Museum.Volume", AudioListener.volume);
            PlayerPrefs.Save();
        }

        public static string GuideKey(Exhibit exhibit)
        {
            string name = exhibit != null ? exhibit.ArtifactName : "";
            if (name.IndexOf("Golden Funerary Mask", StringComparison.OrdinalIgnoreCase) >= 0) return "GoldenMask";
            if (name.IndexOf("Golden Throne", StringComparison.OrdinalIgnoreCase) >= 0) return "GoldenThrone";
            if (name.IndexOf("Canopic Chest", StringComparison.OrdinalIgnoreCase) >= 0) return "CanopicChest";
            if (name.IndexOf("Funerary Bed", StringComparison.OrdinalIgnoreCase) >= 0) return "FuneraryBed";
            if (name.IndexOf("Ushabti", StringComparison.OrdinalIgnoreCase) >= 0) return "Ushabti";
            return "MuseumContext";
        }

        public static bool PlayGuide(Exhibit exhibit)
        {
            if (instance == null || instance.player == null || exhibit == null) return false;
            StopGuide();
            AudioClip clip = NarrationCatalog.Clip(exhibit.Narration);
            if (clip == null) return false;
            instance.player.clip = clip;
            instance.player.Play();
            instance.playingExhibit = exhibit;
            return true;
        }

        public static void StopGuide()
        {
            if (instance != null && instance.player != null)
            {
                instance.player.Stop();
                instance.player.clip = null;
                instance.playingExhibit = null;
            }
        }

        private void Styles()
        {
            if (heading != null) return;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 38, fontStyle = FontStyle.Bold, wordWrap = true };
            heading.normal.textColor = gold;
            body = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true };
            body.normal.textColor = new Color(.95f, .93f, .87f);
            small = new GUIStyle(body) { fontSize = 15 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            button.normal.textColor = Color.white;
        }

        private void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void ChromeStyles()
        {
            if (roundStyle != null) return;
            roundedTexture = new Texture2D(48, 48, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            Color[] pixels = new Color[48 * 48];
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                float dx = Mathf.Max(11 - x, 0, x - 36);
                float dy = Mathf.Max(11 - y, 0, y - 36);
                float alpha = Mathf.Clamp01(12f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * 48 + x] = new Color(1, 1, 1, alpha);
            }
            roundedTexture.SetPixels(pixels);
            roundedTexture.Apply();
            roundStyle = new GUIStyle { border = new RectOffset(16, 16, 16, 16) };
            roundStyle.normal.background = roundedTexture;
        }

        private void Pill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Box(rect, GUIContent.none, roundStyle);
            GUI.color = previous;
        }

        private void DrawGalleryChrome(bool home)
        {
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 900f);
            if (scale <= 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUIStyle hint = new GUIStyle(GUI.skin.label) {
                fontSize = 17, alignment = TextAnchor.MiddleCenter };
            hint.normal.textColor = new Color(1f, .91f, .73f);
            GUIStyle link = new GUIStyle(hint);
            link.hover.textColor = Color.white;
            if (GUI.Button(new Rect(22, h - 52, 82, 34), "Home", link)) OpenPage(Page.Welcome);
            if (GUI.Button(new Rect(106, h - 52, 95, 34), "Settings", link)) OpenPage(Page.Settings);
            if (GUI.Button(new Rect(203, h - 52, 105, 34), "Gestures", link)) OpenPage(Page.Gestures);
            if (!MouseLookActive && (interaction == null || !interaction.IsInspecting))
            {
                if (GUI.Button(new Rect(w / 2 - 290, h - 49, 190, 30), "Resume mouse look", link))
                    ResumeMouseLook();
                GUI.Label(new Rect(w / 2 - 95, h - 49, 385, 30), "WASD Walk · Q / E Turn", hint);
            }
            if (avatarMode != null && (interaction == null || !interaction.IsInspecting) &&
                GUI.Button(new Rect(w - 280, h - 52, 260, 34),
                    avatarMode.AvatarModeEnabled ? "F8 · Switch view (Third person)" : "F8 · Switch view (First person)", link))
                SetViewMode(!avatarMode.AvatarModeEnabled);
            if (MouseLookActive && (interaction == null || !interaction.IsInspecting))
            {
                Fill(new Rect(w / 2 - 9, h / 2, 18, 2), Color.white);
                Fill(new Rect(w / 2, h / 2 - 9, 2, 18), Color.white);
            }
            GUI.matrix = previous;
        }
        private Texture2D IconTexture(string name)
        {
            if (icons.TryGetValue(name, out Texture2D existing)) return existing;
            var segments = new List<(Vector2 a, Vector2 b)>();
            Vector2 V(float x, float y) => new Vector2(x, y);
            void Path(params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++) segments.Add((points[i - 1], points[i]));
            }
            void Circle(Vector2 center, float radius)
            {
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f, b = (i + 1) * Mathf.PI / 12f;
                    segments.Add((center + V(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                                  center + V(Mathf.Cos(b), Mathf.Sin(b)) * radius));
                }
            }
            if (name == "Eye" || name == "Home Eye")
            {
                for (int i = 0; i < 20; i++)
                {
                    float a = i / 20f, b = (i + 1) / 20f;
                    segments.Add((V(2 + 28*a, 16 - 8*Mathf.Sin(a*Mathf.PI)),
                                  V(2 + 28*b, 16 - 8*Mathf.Sin(b*Mathf.PI))));
                    segments.Add((V(2 + 28*a, 16 + 8*Mathf.Sin(a*Mathf.PI)),
                                  V(2 + 28*b, 16 + 8*Mathf.Sin(b*Mathf.PI))));
                }
                Circle(V(16,16), 4);
            }
            else if (name == "Home")
            {
                Path(V(3,15),V(16,4),V(29,15));
                Path(V(7,13),V(7,28),V(25,28),V(25,13));
                Path(V(13,28),V(13,19),V(19,19),V(19,28));
            }
            else if (name == "Gallery" || name == "Home Temple")
            {
                Path(V(3,11),V(16,4),V(29,11),V(3,11));
                Path(V(4,28),V(28,28));
                Path(V(6,24),V(26,24));
                foreach (float x in new[] { 8f, 16f, 24f }) Path(V(x,13),V(x,23));
            }
            else if (name == "Home Audio")
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = Mathf.PI + i * Mathf.PI / 16, b = Mathf.PI + (i + 1) * Mathf.PI / 16;
                    segments.Add((V(16 + 12*Mathf.Cos(a), 17 + 12*Mathf.Sin(a)),
                                  V(16 + 12*Mathf.Cos(b), 17 + 12*Mathf.Sin(b))));
                }
                Path(V(4,17),V(4,24),V(9,26),V(9,18),V(4,17));
                Path(V(28,17),V(28,24),V(23,26),V(23,18),V(28,17));
            }
            else if (name == "Home Info")
            {
                Circle(V(16,16), 12);
                Path(V(16,14),V(16,23));
                Circle(V(16,9), 1);
            }
            else if (name == "Home Rotate")
            {
                Circle(V(16,16), 9);
                Path(V(5,12),V(7,7),V(12,8));
                Path(V(27,20),V(25,25),V(20,24));
            }
            else if (name == "Home Point")
            {
                Path(V(9,20),V(6,16),V(8,14),V(13,18),V(13,5),V(16,4),V(18,15),
                     V(21,12),V(24,14),V(27,17),V(25,25),V(20,29),V(12,28),V(9,20));
            }
            else if (name == "Home Pinch")
            {
                Path(V(5,25),V(8,16),V(14,9),V(17,10),V(16,13),V(12,18),V(18,15),
                     V(24,17),V(26,21),V(23,27),V(14,29));
                Path(V(14,6),V(18,4),V(21,7));
            }
            else if (name == "Gesture Help")
            {
                Path(V(8,19),V(4,14),V(3,17),V(8,27),V(12,30),V(22,29),V(28,22),V(28,12),V(25,11),V(23,17));
                Path(V(23,17),V(23,7),V(20,6),V(18,15),V(18,4),V(15,3),V(13,15),V(13,6),V(10,5),V(8,19));
            }
            else
            {
                Circle(V(16,16), 8);
                Circle(V(16,16), 3);
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4;
                    Vector2 dir = V(Mathf.Cos(angle), Mathf.Sin(angle));
                    segments.Add((V(16,16) + dir*8, V(16,16) + dir*13));
                }
            }
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
            Color[] pixels = new Color[size * size];
            Color color = name.StartsWith("Home ", StringComparison.Ordinal)
                ? gold : new Color(.27f, .19f, .10f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 point = V((x + .5f) * 32 / size, (size - y - .5f) * 32 / size);
                float distance = 100;
                foreach (var segment in segments)
                {
                    Vector2 delta = segment.b - segment.a;
                    float t = Mathf.Clamp01(Vector2.Dot(point - segment.a, delta) / delta.sqrMagnitude);
                    distance = Mathf.Min(distance, Vector2.Distance(point, segment.a + t * delta));
                }
                color.a = Mathf.Clamp01((1.55f - distance) * 1.5f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            icons[name] = texture;
            return texture;
        }
        private void DrawSettings()
        {
            GUI.Label(new Rect(45, 75, 850, 55), "Visitor Settings", heading);
            GUI.Label(new Rect(48, 140, 440, 38), $"Walking speed  {WalkSpeed:0.0}×", body);
            WalkSpeed = GestureSlider(new Rect(48, 185, 420, 26), WalkSpeed, .5f, 2f);
            GUI.Label(new Rect(48, 230, 440, 38), $"Look sensitivity  {LookSensitivity:0.0}×", body);
            LookSensitivity = GestureSlider(new Rect(48, 275, 420, 26), LookSensitivity, .3f, 2.5f);
            GUI.Label(new Rect(48, 320, 440, 38), $"Audio volume  {AudioListener.volume:P0}", body);
            AudioListener.volume = GestureSlider(new Rect(48, 365, 420, 26), AudioListener.volume, 0f, 1f);
            InvertLook = GestureToggle(new Rect(530, 145, 450, 42), InvertLook, "Invert vertical look", button);
            ShowDiagnostics = GestureToggle(new Rect(530, 205, 450, 42), ShowDiagnostics, "Show gesture diagnostics", button);
            DrawViewChoices(755, 265);
            GUI.Label(new Rect(530, 335, 480, 115),
                "WASD walks. Mouse or Q and E turns. Esc releases the cursor. Hold the right mouse button to look while the cursor is free.", body);
            if (GestureButton(new Rect(48, 515, 225, 45), "Save settings", button)) { SaveSettings(); notice = "Settings saved."; }
            GUI.Label(new Rect(48, 565, 400, 32), notice, small);
            if (GestureNavigationButton(new Rect(735, 515, 305, 45), "Return to gallery", button)) CloseMenu();
        }

        private void OnGUI()
        {
            if (!menuOpen && interaction != null && interaction.IsInspecting) return;

            Styles();
            int previousDepth = GUI.depth;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.depth = -1000;

            DrawMenu();

            GUI.matrix = previousMatrix;
            GUI.depth = previousDepth;
        }

        private void DrawMenu()
        {
            if (!menuOpen)
            {
                DrawGalleryChrome(false);
                return;
            }

            if (page == Page.Welcome)
            {
                DrawHomeScreen();
                return;
            }

            if (page != Page.Settings)
            {
                DrawExperiencePage();
                return;
            }

            DrawSettingsPage();
        }

        private void DrawSettingsPage()
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.01f, .015f, .025f, .92f));
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1100f, Screen.height / 650f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1100 * scale) / 2,
                (Screen.height - 650 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Fill(new Rect(15, 15, 1070, 620), gold);
            Fill(new Rect(17, 17, 1066, 616), ink);
            GUI.Label(new Rect(45, 30, 900, 28), "PHARAOH'S TOUCH  /  VIRTUAL MUSEUM", small);
            if (GestureNavigationButton(new Rect(925, 30, 125, 34), "Back", button)) OpenPage(Page.Welcome);
            DrawSettings();
            if (menuOpen) DrawHomePointer();
        }
    }
}
