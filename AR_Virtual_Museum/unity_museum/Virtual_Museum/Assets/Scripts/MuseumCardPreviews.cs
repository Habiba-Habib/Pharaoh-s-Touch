using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PharaohsTouch
{
    // Small, cached renders of the actual exhibit meshes for collection cards.
    public sealed class MuseumCardPreviews : MonoBehaviour
    {
        private const int PreviewLayer = 29;
        private readonly Dictionary<Exhibit, Texture2D> images = new Dictionary<Exhibit, Texture2D>();
        private bool building;
        public Texture2D Get(Exhibit exhibit) =>
            exhibit != null && images.TryGetValue(exhibit, out var image) ? image : null;

        public void Prepare(Exhibit[] exhibits)
        {
            if (!building) StartCoroutine(Build(exhibits));
        }

        private IEnumerator Build(Exhibit[] exhibits)
        {
            building = true;
            yield return null;
            foreach (var exhibit in exhibits)
            {
                if (exhibit == null || images.ContainsKey(exhibit)) continue;
                Texture2D image = null;
                try { image = Render(exhibit); }
                catch (System.Exception error) { Debug.LogWarning("Exhibit preview could not be rendered: " + error.Message); }
                if (image != null) images[exhibit] = image;
                yield return null;
            }
            building = false;
        }

        private static bool IsDisplayPart(Transform item, Transform root)
        {
            for (var t = item; t != null; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("display case") || n.Contains("glass panel") || n.Contains("plaque") ||
                    n.Contains("label text") || n.Contains("spotlight")) return true;
                if (t == root) break;
            }
            return false;
        }

        private Texture2D Render(Exhibit exhibit)
        {
            Transform root = exhibit.RotatableRoot;
            var sources = new List<Renderer>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && r.gameObject.activeInHierarchy &&
                    (r is MeshRenderer || r is SkinnedMeshRenderer) && !IsDisplayPart(r.transform, root))
                    sources.Add(r);
            if (sources.Count == 0) return null;
            Bounds bounds = sources[0].bounds;
            foreach (var r in sources) bounds.Encapsulate(r.bounds);
            if (bounds.extents.magnitude < .001f) return null;

            var stage = new GameObject("Temporary card preview");
            stage.transform.position = new Vector3(0, -2000, 0);
            var baked = new List<Mesh>();
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                var model = new GameObject("Preview model").transform;
                model.SetParent(stage.transform, false);
                Vector3 direction = exhibit.HasPreferredInspectionDirection
                    ? exhibit.PreferredInspectionDirection : Vector3.back;
                model.localRotation = Quaternion.FromToRotation(direction, Vector3.back);
                model.localScale = Vector3.one / bounds.extents.magnitude;
                foreach (var r in sources)
                {
                    Mesh mesh = null;
                    if (r is SkinnedMeshRenderer skin)
                    {
                        mesh = new Mesh();
                        skin.BakeMesh(mesh);
                        baked.Add(mesh);
                    }
                    else mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh == null) continue;
                    var copy = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
                    copy.layer = PreviewLayer;
                    copy.transform.SetParent(model, false);
                    copy.transform.localPosition = r.transform.position - bounds.center;
                    copy.transform.localRotation = r.transform.rotation;
                    copy.transform.localScale = r.transform.lossyScale;
                    copy.GetComponent<MeshFilter>().sharedMesh = mesh;
                    copy.GetComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                }
                var cameraObject = new GameObject("Preview camera", typeof(Camera));
                cameraObject.transform.SetParent(stage.transform, false);
                cameraObject.transform.localPosition = new Vector3(0, 0, -5);
                var camera = cameraObject.GetComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = 1.18f;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 20;
                camera.cullingMask = 1 << PreviewLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.045f, .055f, .075f, 1);
                AddLight(stage.transform, new Vector3(-2, 3, -3), new Color(1, .82f, .59f), 50);
                AddLight(stage.transform, new Vector3(2, 1, 1), new Color(1, .59f, .23f), 35);
                AddLight(stage.transform, new Vector3(2, 0, -2), new Color(.7f, .8f, 1), 18);
                target = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32);
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                var image = new Texture2D(320, 180, TextureFormat.RGB24, false) {
                    hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                image.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
                image.Apply();
                return image;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) { target.Release(); Destroy(target); }
                foreach (var mesh in baked) Destroy(mesh);
                stage.SetActive(false);
                Destroy(stage);
            }
        }

        private static void AddLight(Transform parent, Vector3 position, Color color, float intensity)
        {
            var obj = new GameObject("Preview light", typeof(Light));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            var light = obj.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = 12;
            light.cullingMask = 1 << PreviewLayer;
        }

        private void OnDestroy()
        {
            foreach (var image in images.Values) if (image != null) Destroy(image);
            images.Clear();
        }
    }
}
