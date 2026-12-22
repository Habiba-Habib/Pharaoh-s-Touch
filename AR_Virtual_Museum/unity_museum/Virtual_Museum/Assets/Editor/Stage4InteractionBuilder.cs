#if UNITY_EDITOR
using System.Linq;
using PharaohsTouch;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PharaohsTouch.Editor
{
    public static class Stage4InteractionBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string RootName = "07 - Stage 4 Interaction System";

        [InitializeOnLoadMethod]
        private static void BuildWhenMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath && GameObject.Find(RootName) == null)
                    Build();
            };
        }

        [MenuItem("Tools/Pharaoh's Touch/Build Stage 4 Interaction System")]
        public static void Build()
        {
            if (!System.IO.File.Exists(ScenePath)) { Debug.LogError($"Scene not found: {ScenePath}"); return; }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Camera camera = Camera.main;
            GameObject existing = GameObject.Find(RootName);
            if (existing != null && camera != null && camera.transform.IsChildOf(existing.transform))
                camera.transform.SetParent(null, true);
            if (existing != null) Object.DestroyImmediate(existing);
            GameObject root = new GameObject(RootName);

            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Gallery Preview Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetPositionAndRotation(new Vector3(0, 2.65f, -11.25f), Quaternion.identity);
                camera = cameraObject.GetComponent<Camera>();
                camera.nearClipPlane = 0.08f;
                camera.farClipPlane = 100f;
                camera.fieldOfView = 61f;
            }

            GameObject visitor = new GameObject("Visitor Controller");
            visitor.transform.SetParent(root.transform);
            visitor.transform.SetPositionAndRotation(camera.transform.position, Quaternion.Euler(0, camera.transform.eulerAngles.y, 0));
            CharacterController character = visitor.AddComponent<CharacterController>();
            character.height = 1.75f; character.radius = 0.32f; character.center = new Vector3(0, 0.875f, 0); character.stepOffset = 0.25f;
            camera.transform.SetParent(visitor.transform, true);
            camera.transform.localPosition = new Vector3(0, 1.62f, 0);
            camera.transform.localRotation = Quaternion.Euler(camera.transform.eulerAngles.x, 0, 0);
            FirstPersonGalleryController movement = visitor.AddComponent<FirstPersonGalleryController>();
            movement.Configure(camera);

            MouseKeyboardExhibitInput input = visitor.AddComponent<MouseKeyboardExhibitInput>();
            MuseumInteractionController interaction = visitor.AddComponent<MuseumInteractionController>();
            MuseumInfoPanel panel = BuildUi(root.transform, interaction);
            interaction.Configure(camera, input, panel, movement);

            BuildTemporaryTests(root.transform);
            EnsureEventSystem(root.transform);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            Debug.Log("Stage 4 interaction system created. Neutral test objects are temporary and are not artifact representations.");
        }

        private static void BuildTemporaryTests(Transform root)
        {
            Transform tests = new GameObject("TEMPORARY Neutral Interaction Test Objects").transform;
            tests.SetParent(root);
            AddTest(tests, "CentralMaskExhibit", "Tutankhamun's Golden Funerary Mask", "New Kingdom, 18th Dynasty (temporary text)", "A licensed, detailed model will replace this neutral test volume.", "The final interpretation and historical details require curatorial verification.", 0.75f, new Vector3(0, 1.65f, -0.4f));
            AddTest(tests, "GoldenThroneExhibit", "Golden Throne", "New Kingdom, 18th Dynasty (temporary text)", "Temporary interaction test volume for the future throne model.", "Final significance text is pending verified source research.", 1.0f, new Vector3(6.05f, 1.5f, -5f));
            AddTest(tests, "RoyalChariotExhibit", "Royal Chariot", "New Kingdom, 18th Dynasty (temporary text)", "Temporary interaction test volume for the future chariot model.", "Final significance text is pending verified source research.", 1.4f, new Vector3(5.55f, 1.35f, 6.15f));
            AddTest(tests, "JewelryExhibit", "Royal Jewelry and Amulets", "New Kingdom, 18th Dynasty (temporary text)", "Temporary interaction test volume for a future grouped jewelry display.", "Final significance text is pending verified source research.", 0.65f, new Vector3(-6.05f, 1.15f, -5f));
            AddTest(tests, "CanopicShrineExhibit", "Canopic Shrine", "New Kingdom, 18th Dynasty (temporary text)", "Temporary interaction test volume for the future shrine model.", "Final significance text is pending verified source research.", 1.0f, new Vector3(0, 1.55f, 9.6f));
            AddTest(tests, "UshabtiExhibit", "Ushabti Figures", "Period pending exact-model verification", "Temporary interaction test volume for a future group of licensed figurine models.", "Final significance text depends on the exact objects selected.", 0.7f, new Vector3(-5.75f, 1.25f, 6.15f));
        }

        private static void AddTest(Transform parent, string caseName, string title, string period, string description, string significance, float radius, Vector3 position)
        {
            GameObject caseObject = GameObject.Find(caseName);
            if (caseObject == null) return;
            Transform slot = caseObject.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("ARTIFACT MODEL SLOT"));
            if (slot == null) return;
            foreach (Transform child in slot.Cast<Transform>().Where(t => t.name.StartsWith("TEMP TEST VOLUME")).ToArray())
                Object.DestroyImmediate(child.gameObject);
            if (caseName == "CentralMaskExhibit" && AssetDatabase.LoadAssetAtPath<GameObject>(TutankhamunMaskInstaller.ModelPath) != null)
                return;
            GameObject test = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            test.name = $"TEMP TEST VOLUME - {title} - REPLACE WITH LICENSED MODEL";
            test.transform.SetParent(slot, false);
            test.transform.localPosition = Vector3.zero;
            test.transform.localScale = new Vector3(radius * 0.55f, radius, radius * 0.55f);
            Renderer renderer = test.GetComponent<Renderer>();
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = "Temporary Neutral Test Material (Runtime Copy)";
            material.color = new Color(0.23f, 0.25f, 0.27f);
            material.EnableKeyword("_EMISSION");
            renderer.sharedMaterial = material;
            Exhibit exhibit = test.AddComponent<Exhibit>();
            exhibit.Configure(title, period, description, significance, test.transform, radius);
        }

        private static MuseumInfoPanel BuildUi(Transform root, MuseumInteractionController controller)
        {
            GameObject canvasObject = new GameObject("Museum Interaction UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root);
            Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = 0.5f;

            TMP_Text status = Text(canvasObject.transform, "Selection Status", "Click an exhibit to inspect it", 23, TextAlignmentOptions.Center);
            RectTransform statusRect = status.rectTransform; statusRect.anchorMin = new Vector2(0.32f, 0.91f); statusRect.anchorMax = new Vector2(0.68f, 0.975f); statusRect.offsetMin = statusRect.offsetMax = Vector2.zero;

            GameObject panel = UiObject(canvasObject.transform, "Artifact Information Panel", new Vector2(0.69f, 0.14f), new Vector2(0.975f, 0.86f), new Color(0.035f, 0.045f, 0.065f, 0.96f));
            GameObject content = new GameObject("Selected Artifact Content", typeof(RectTransform)); content.transform.SetParent(panel.transform, false); Stretch(content.GetComponent<RectTransform>());
            TMP_Text title = AnchoredText(content.transform, "Artifact Name", 31, new Vector2(0.07f, 0.79f), new Vector2(0.93f, 0.94f), TextAlignmentOptions.TopLeft);
            title.color = new Color(0.86f, 0.67f, 0.34f);
            TMP_Text period = AnchoredText(content.transform, "Historical Period", 18, new Vector2(0.07f, 0.68f), new Vector2(0.93f, 0.79f), TextAlignmentOptions.TopLeft);
            TMP_Text description = AnchoredText(content.transform, "Description", 19, new Vector2(0.07f, 0.39f), new Vector2(0.93f, 0.68f), TextAlignmentOptions.TopLeft);
            TMP_Text significance = AnchoredText(content.transform, "Significance", 18, new Vector2(0.07f, 0.16f), new Vector2(0.93f, 0.39f), TextAlignmentOptions.TopLeft);
            GameObject close = UiObject(content.transform, "Close Button", new Vector2(0.62f, 0.035f), new Vector2(0.93f, 0.13f), new Color(0.62f, 0.43f, 0.20f, 1));
            Button button = close.AddComponent<Button>(); button.targetGraphic = close.GetComponent<Image>(); UnityEventTools.AddPersistentListener(button.onClick, controller.DeselectExhibit);
            TMP_Text closeText = Text(close.transform, "Label", "RETURN TO GALLERY", 15, TextAlignmentOptions.Center); Stretch(closeText.rectTransform);

            GameObject help = UiObject(canvasObject.transform, "Controls Help", new Vector2(0.025f, 0.025f), new Vector2(0.36f, 0.145f), new Color(0.035f, 0.045f, 0.065f, 0.9f));
            TMP_Text helpText = Text(help.transform, "Help Text", "WASD / ARROWS  Move     RIGHT-DRAG  Look\nCLICK  Select     DRAG  Rotate     WHEEL  Zoom\nR  Reset artifact     ESC  Return to gallery", 17, TextAlignmentOptions.Center); Stretch(helpText.rectTransform);

            MuseumInfoPanel info = canvasObject.AddComponent<MuseumInfoPanel>();
            info.Configure(panel, status, title, period, description, significance);
            return info;
        }

        private static void EnsureEventSystem(Transform parent)
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            GameObject system = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            system.transform.SetParent(parent);
        }

        private static GameObject UiObject(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image)); item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            item.GetComponent<Image>().color = color; return item;
        }

        private static TMP_Text AnchoredText(Transform parent, string name, float size, Vector2 min, Vector2 max, TextAlignmentOptions alignment)
        {
            TMP_Text text = Text(parent, name, name, size, alignment); text.rectTransform.anchorMin = min; text.rectTransform.anchorMax = max; text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero; return text;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size, TextAlignmentOptions alignment)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); item.transform.SetParent(parent, false);
            TMP_Text text = item.GetComponent<TMP_Text>(); text.text = value; text.fontSize = size; text.alignment = alignment; text.color = new Color(0.94f, 0.91f, 0.84f); text.textWrappingMode = TextWrappingModes.Normal; return text;
        }

        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
#endif
