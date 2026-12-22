using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    // A real 3D scene view. Only model meshes are copied, so display cases and labels stay in the gallery.
    public sealed class MuseumInspectionStage : MonoBehaviour
    {
        private const int StageLayer = 30;
        private const float Duration = .7f;
        private GameObject stageRoot;
        private Transform modelRoot;
        private Camera stageCamera, galleryCamera;
        private MuseumInteractionController interaction;
        private Exhibit exhibit;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Material outlineCore, outlineHalo, glowMaterial;
        private Transform floorGlow;
        private Vector3 startPosition, destination;
        private Quaternion initialOrientation;
        private float fitScale, startScale, baseOffset, started, yaw, tilt, zoom = 1f, displayedZoom = 1f;
        private float panelProgress;
        private Vector2 scroll;
        private GUIStyle title, textStyle, label, action, panelStyle;
        private Texture2D rounded;
        private readonly Color gold = new Color(1f, .73f, .35f);
        private bool galleryWasEnabled;
        private GestureMuseumBridge gestureBridge;

        public bool IsActive => exhibit != null && stageRoot != null;

        public bool Show(Exhibit selected, Camera visitor, MuseumInteractionController controller)
        {
            Hide();
            if (selected == null || visitor == null) return false;
            Transform sourceRoot = selected.RotatableRoot;
            var sources = new List<MeshRenderer>();
            foreach (MeshRenderer renderer in sourceRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    renderer.GetComponent<MeshFilter>()?.sharedMesh == null || IsDisplayPart(renderer.transform, sourceRoot))
                    continue;
                sources.Add(renderer);
            }
            var skinned = new List<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer renderer in sourceRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (renderer.enabled && renderer.gameObject.activeInHierarchy && !IsDisplayPart(renderer.transform, sourceRoot))
                    skinned.Add(renderer);
            if (sources.Count + skinned.Count == 0) return false;

            Shader outline = Resources.Load<Shader>("MuseumInspection/GoldOutline");
            Shader glow = Resources.Load<Shader>("MuseumInspection/StageGlow");
            if (outline == null || glow == null) { Debug.LogError("Inspection shaders are unavailable."); return false; }

            Bounds bounds = sources.Count > 0 ? sources[0].bounds : skinned[0].bounds;
            foreach (var renderer in sources) bounds.Encapsulate(renderer.bounds);
            foreach (var renderer in skinned) bounds.Encapsulate(renderer.bounds);
            if (bounds.extents.magnitude < .0001f) return false;

            galleryCamera = visitor;
            galleryWasEnabled = visitor.enabled;
            interaction = controller;
            gestureBridge = FindFirstObjectByType<GestureMuseumBridge>();
            exhibit = selected;
            stageRoot = new GameObject("Artifact Inspection Stage");
            stageRoot.transform.position = new Vector3(0, -1000, 0);
            GameObject cameraObject = new GameObject("Inspection Camera", typeof(Camera));
            cameraObject.transform.SetParent(stageRoot.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.5f, -10);
            cameraObject.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -1.5f, 10), Vector3.up);
            stageCamera = cameraObject.GetComponent<Camera>();
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color(.018f, .025f, .04f);
            stageCamera.cullingMask = 1 << StageLayer;
            stageCamera.fieldOfView = 32f;
            stageCamera.nearClipPlane = .1f;
            stageCamera.farClipPlane = 50f;
            stageCamera.depth = visitor.depth + 1;

            outlineCore = MakeMaterial(outline);
            outlineCore.SetColor("_Color", new Color(1f, .64f, .22f, .95f));
            outlineCore.SetFloat("_Width", 2.8f);
            outlineHalo = MakeMaterial(outline);
            outlineHalo.SetColor("_Color", new Color(1f, .49f, .10f, .17f));
            outlineHalo.SetFloat("_Width", 9f);
            glowMaterial = MakeMaterial(glow);
            Texture2D radial = MakeRadialTexture();
            glowMaterial.SetTexture("_MainTex", radial);
            glowMaterial.SetColor("_Color", new Color(1f, .47f, .10f, .65f));
            Material backdropMaterial = MakeMaterial(glow);
            backdropMaterial.SetTexture("_MainTex", radial);
            backdropMaterial.SetColor("_Color", new Color(.32f, .18f, .07f, .28f));
            GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name = "Soft stage light";
            backdrop.layer = StageLayer;
            Destroy(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(stageRoot.transform, true);
            backdrop.transform.position = stageCamera.ViewportToWorldPoint(new Vector3(.305f, .53f, 15));
            backdrop.transform.rotation = stageCamera.transform.rotation;
            backdrop.transform.localScale = new Vector3(12, 10, 1);
            backdrop.GetComponent<MeshRenderer>().sharedMaterial = backdropMaterial;

            modelRoot = new GameObject("Selected model").transform;
            modelRoot.SetParent(stageRoot.transform, false);
            foreach (var renderer in sources)
                CopyMesh(renderer.GetComponent<MeshFilter>().sharedMesh, renderer.sharedMaterials,
                    renderer.transform, bounds.center);
            foreach (var renderer in skinned)
            {
                var mesh = new Mesh();
                renderer.BakeMesh(mesh);
                owned.Add(mesh);
                CopyMesh(mesh, renderer.sharedMaterials, renderer.transform, bounds.center);
            }

            AddLight("Key light", new Vector3(-3, 4, -4), new Color(1f, .84f, .64f), 75f, 15f);
            AddLight("Rim light", new Vector3(3, 2, 3), new Color(1f, .55f, .20f), 55f, 13f);
            AddLight("Fill light", new Vector3(3, 1, -4), new Color(.65f, .78f, 1f), 32f, 13f);

            float distance = 10f;
            float angle = Mathf.Atan(Mathf.Tan(stageCamera.fieldOfView * Mathf.Deg2Rad / 2f)
                * Mathf.Min(.68f, .47f * stageCamera.aspect));
            float radius = distance * Mathf.Sin(angle);
            fitScale = radius / bounds.extents.magnitude;
            baseOffset = bounds.extents.y * fitScale;
            destination = stageCamera.ViewportToWorldPoint(new Vector3(.305f, .53f, distance));
            Vector3 viewport = visitor.WorldToViewportPoint(bounds.center);
            if (viewport.z <= 0) viewport = new Vector3(.5f, .53f, distance);
            startPosition = stageCamera.ViewportToWorldPoint(new Vector3(
                Mathf.Clamp(viewport.x, .12f, .85f), Mathf.Clamp(viewport.y, .18f, .82f), distance));
            startScale = fitScale * .42f;
            Vector3 viewDirection = selected.HasPreferredInspectionDirection
                ? selected.PreferredInspectionDirection : visitor.transform.position - bounds.center;
            viewDirection.y = 0;
            initialOrientation = viewDirection.sqrMagnitude > .001f
                ? Quaternion.FromToRotation(viewDirection.normalized, Vector3.back) : Quaternion.identity;

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Soft illumination beneath model";
            floor.layer = StageLayer;
            Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(stageRoot.transform, true);
            floor.transform.rotation = Quaternion.Euler(90, 0, 0);
            floor.transform.position = destination + Vector3.down * baseOffset;
            float spread = Mathf.Max(.8f, baseOffset * 2.5f);
            floor.transform.localScale = new Vector3(spread, spread * .75f, 1);
            floor.GetComponent<MeshRenderer>().sharedMaterial = glowMaterial;
            floorGlow = floor.transform;
            started = Time.unscaledTime;
            yaw = tilt = 0f;
            zoom = displayedZoom = 1f;
            panelProgress = 0f;
            scroll = Vector2.zero;
            galleryCamera.enabled = false;
            return true;
        }

        private static bool IsDisplayPart(Transform part, Transform root)
        {
            for (Transform current = part; current != null; current = current.parent)
            {
                string n = current.name.ToLowerInvariant();
                if (n.Contains("glass") || n.Contains("display case") || n.Contains("plaque") ||
                    n.Contains("label text") || n.Contains("spotlight")) return true;
                if (current == root) break;
            }
            return false;
        }

        private Material MakeMaterial(Shader shader)
        {
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            owned.Add(material);
            return material;
        }

        private void CopyMesh(Mesh mesh, Material[] materials, Transform source, Vector3 center)
        {
            var copy = new GameObject("Model mesh", typeof(MeshFilter), typeof(MeshRenderer));
            copy.layer = StageLayer;
            copy.transform.SetParent(modelRoot, false);
            copy.transform.localPosition = source.position - center;
            copy.transform.localRotation = source.rotation;
            copy.transform.localScale = source.lossyScale;
            copy.GetComponent<MeshFilter>().sharedMesh = mesh;
            copy.GetComponent<MeshRenderer>().sharedMaterials = materials;
            foreach (Material material in new[] { outlineHalo, outlineCore })
            {
                var outline = new GameObject("Golden silhouette", typeof(MeshFilter), typeof(MeshRenderer));
                outline.layer = StageLayer;
                outline.transform.SetParent(copy.transform, false);
                outline.GetComponent<MeshFilter>().sharedMesh = mesh;
                var slots = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                var renderer = outline.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private void AddLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(stageRoot.transform, false);
            go.transform.localPosition = position;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.cullingMask = 1 << StageLayer;
        }

        private Texture2D MakeRadialTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1).magnitude;
                float alpha = Mathf.Pow(Mathf.Clamp01(1 - r), 2.4f);
                pixels[y * size + x] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            owned.Add(texture);
            return texture;
        }

        public void Rotate(Vector2 delta)
        {
            yaw -= delta.x;
            tilt = Mathf.Clamp(tilt + delta.y, -20f, 20f);
        }

        public void Zoom(float amount) => zoom = Mathf.Clamp(zoom + amount * .22f, .72f, 1.12f);
        public void ResetView() { yaw = tilt = 0; zoom = 1; }

        private void Update()
        {
            if (!IsActive) return;
            float t = Mathf.Clamp01((Time.unscaledTime - started) / Duration);
            t = t * t * (3 - 2 * t);
            displayedZoom = Mathf.Lerp(displayedZoom, zoom, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
            Vector3 position = Vector3.Lerp(startPosition, destination, t);
            position.y += baseOffset * (displayedZoom - 1) * t;
            modelRoot.position = position;
            modelRoot.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.Euler(tilt, yaw, 0) * initialOrientation, t);
            modelRoot.localScale = Vector3.one * Mathf.Lerp(startScale, fitScale * displayedZoom, t);
            if (floorGlow != null) floorGlow.gameObject.SetActive(t > .7f);
            panelProgress = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .18f) / .82f));
        }

        public void Hide()
        {
            if (galleryCamera != null) galleryCamera.enabled = galleryWasEnabled;
            if (stageRoot != null) { stageRoot.SetActive(false); Destroy(stageRoot); }
            foreach (var item in owned) if (item != null) Destroy(item);
            owned.Clear();
            stageRoot = null; stageCamera = null; modelRoot = null; exhibit = null; galleryCamera = null;
        }

        private void OnDestroy()
        {
            Hide();
            if (rounded != null) Destroy(rounded);
        }

        public static bool PointerOverInterface(Vector2 screenPoint)
        {
            float x = screenPoint.x / Mathf.Max(1, Screen.width);
            float y = 1 - screenPoint.y / Mathf.Max(1, Screen.height);
            return y < .14f || y > .84f || (x > .60f && y > .15f && y < .83f);
        }

        private void InitStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold, wordWrap = true };
            title.normal.textColor = gold;
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true };
            textStyle.normal.textColor = new Color(.91f, .88f, .83f);
            label = new GUIStyle(textStyle) { fontSize = 15, fontStyle = FontStyle.Bold };
            label.normal.textColor = gold;
            action = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold };
            action.normal.textColor = gold;
            rounded = new Texture2D(48, 48, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            Color[] pixels = new Color[48 * 48];
            for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                float dx = Mathf.Max(10 - x, 0, x - 37), dy = Mathf.Max(10 - y, 0, y - 37);
                pixels[y * 48 + x] = new Color(1, 1, 1, Mathf.Clamp01(11 - Mathf.Sqrt(dx * dx + dy * dy)));
            }
            rounded.SetPixels(pixels); rounded.Apply();
            panelStyle = new GUIStyle { border = new RectOffset(15, 15, 15, 15) };
            panelStyle.normal.background = rounded;
            action.border = new RectOffset(15, 15, 15, 15);
            action.normal.background = rounded;
            action.hover.background = rounded;
            action.active.background = rounded;
            action.hover.textColor = gold;
            action.active.textColor = gold;
        }

        private bool ActionButton(Rect rect, string caption)
        {
            Color previous = GUI.backgroundColor;
            bool gestureHover = gestureBridge != null && gestureBridge.InspectionPointerActive &&
                rect.Contains(gestureBridge.InspectionPointerPosition);
            GUI.backgroundColor = gestureHover
                ? new Color(.34f, .25f, .12f, 1) : new Color(.14f, .15f, .18f, 1);
            bool clicked = GUI.Button(rect, caption, action);
            if (gestureBridge != null && gestureBridge.ConsumeInspectionPinch(
                new Rect(rect.x - 24, rect.y - 18, rect.width + 48, rect.height + 36)))
                clicked = true;
            GUI.backgroundColor = previous;
            return clicked;
        }

        private void Surface(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Box(rect, GUIContent.none, panelStyle);
            GUI.color = previous;
        }

        private static string Clean(string value)
        {
            string plain = Regex.Replace(value ?? "", "<[^>]*>", "");
            return Regex.Replace(plain, @"(?im)^\s*(PERIOD|MATERIAL|OBJECT & BACKGROUND|SIGNIFICANCE|VERIFIED FACT)\s*",
                "").Trim();
        }

        private void OnGUI()
        {
            if (!IsActive || MuseumVisitorMenu.IsOpen) return;
            InitStyles();
            Matrix4x4 previous = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -1100;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1440f, Screen.height / 900f, 1));
            void CloseInspection()
            {
                GUI.matrix = previous;
                GUI.depth = depth;
                interaction?.DeselectExhibit();
                GUIUtility.ExitGUI();
            }
            Color border = new Color(.54f, .39f, .20f, .85f);
            Color navy = new Color(.035f, .045f, .065f, .97f);
            GUI.Label(new Rect(55, 32, 380, 42), "PHARAOH'S TOUCH", title);
            GUI.Label(new Rect(57, 74, 380, 24), "ARTIFACT INSPECTION", label);
            if (ActionButton(new Rect(1160, 38, 220, 48), "Return to gallery"))
                CloseInspection();

            float offset = (1 - panelProgress) * 570;
            Rect panel = new Rect(875 + offset, 150, 510, 590);
            Surface(panel, border);
            Surface(new Rect(panel.x + 2, panel.y + 2, panel.width - 4, panel.height - 4), navy);
            if (ActionButton(new Rect(panel.x + 449, 165, 43, 43), "×"))
                CloseInspection();
            GUI.Label(new Rect(panel.x + 26, 171, 408, 76), exhibit.ArtifactName, title);
            string period = Clean(exhibit.HistoricalPeriod);
            GUI.Label(new Rect(panel.x + 26, 245, 458, 70), period, textStyle);

            float width = 448;
            string description = Clean(exhibit.Description);
            string significance = Clean(exhibit.Significance);
            float descHeight = Mathf.Max(60, textStyle.CalcHeight(new GUIContent(description), width));
            float sigHeight = Mathf.Max(60, textStyle.CalcHeight(new GUIContent(significance), width));
            scroll = GUI.BeginScrollView(new Rect(panel.x + 25, 321, 462, 325), scroll,
                new Rect(0, 0, width, 62 + descHeight + sigHeight));
            GUI.Label(new Rect(0, 0, width, 24), "DESCRIPTION", label);
            GUI.Label(new Rect(0, 26, width, descHeight), description, textStyle);
            GUI.Label(new Rect(0, 30 + descHeight, width, 24), "HISTORICAL INFORMATION", label);
            GUI.Label(new Rect(0, 56 + descHeight, width, sigHeight), significance, textStyle);
            GUI.EndScrollView();
            if (ActionButton(new Rect(panel.x + 25, 666, 460, 52), "▶   Play Audio Guide"))
                interaction?.PlaySelectedAudioGuide();

            Surface(new Rect(55, 775, 1330, 80), border);
            Surface(new Rect(57, 777, 1326, 76), navy);
            GUI.Label(new Rect(80, 788, 850, 25), "GESTURE HINTS", label);
            GUI.Label(new Rect(80, 814, 850, 30),
                "Point + move: rotate 360°     Two fingers: zoom     Closed fist: close", textStyle);
            if (ActionButton(new Rect(1110, 791, 240, 48), "Close inspection"))
                CloseInspection();
            if (gestureBridge != null && gestureBridge.InspectionPointerActive)
            {
                Vector2 pointer = gestureBridge.InspectionPointerPosition;
                Color previousColor = GUI.color;
                GUI.color = gold;
                GUI.Box(new Rect(pointer.x - 9, pointer.y - 9, 18, 18), GUIContent.none);
                GUI.color = previousColor;
                GUI.Label(new Rect(pointer.x + 14, pointer.y - 15, 90, 28), "Point / Pinch", label);
            }
            GUI.matrix = previous;
            GUI.depth = depth;
        }
    }
}
