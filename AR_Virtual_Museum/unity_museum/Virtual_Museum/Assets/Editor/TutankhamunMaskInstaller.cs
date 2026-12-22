#if UNITY_EDITOR
using System.Linq;
using System.Collections.Generic;
using PharaohsTouch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PharaohsTouch.Editor
{
    public static class TutankhamunMaskInstaller
    {
        public const string ModelPath = "Assets/Artifacts/TutankhamunMask/source/Tutankhamun Gold Mask.fbx";
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string InstalledName = "Tutankhamun Gold Mask - Imported Licensed Model";

        [InitializeOnLoadMethod]
        private static void InstallAfterImport()
        {
            EditorApplication.playModeStateChanged -= InstallAfterPlayMode;
            EditorApplication.playModeStateChanged += InstallAfterPlayMode;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                    return;

                GameObject installed = GameObject.Find(InstalledName);
                Exhibit installedExhibit = installed != null ? installed.GetComponent<Exhibit>() : null;
                if (installedExhibit != null && installedExhibit.HasPreferredInspectionDirection &&
                    installedExhibit.PreferredInspectionDirection.z < -0.9f &&
                    Mathf.Abs(Mathf.DeltaAngle(installed.transform.localEulerAngles.y, 180f)) < 0.1f &&
                    installed.transform.Find("Mask Full Rear Fill - Conservation Display Insert") == null &&
                    installed.transform.Find("Mask Rear Backing - Conservation Display Insert") == null)
                    return;

                if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) != null)
                    Install();
            };
        }

        private static void InstallAfterPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                return;
            EditorApplication.delayCall += Install;
        }

        [MenuItem("Tools/Pharaoh's Touch/Install Imported Tutankhamun Mask %#m")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before installing the mask.");
                return;
            }

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (source == null)
            {
                Debug.LogError($"Mask FBX has not finished importing: {ModelPath}");
                return;
            }

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject exhibitRoot = GameObject.Find("CentralMaskExhibit");
            Transform slot = exhibitRoot?.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name.StartsWith("ARTIFACT MODEL SLOT"));
            if (slot == null)
            {
                Debug.LogError("Central mask artifact slot was not found. Build the Stage 3 display cases first.");
                return;
            }

            foreach (Transform child in slot.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("TEMP TEST VOLUME") || child.name == InstalledName)
                    Object.DestroyImmediate(child.gameObject);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, slot);
            instance.name = InstalledName;
            instance.transform.localPosition = Vector3.zero;
            // Preserve the approved gallery orientation used before the rear-shell discussion.
            instance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            instance.transform.localScale = Vector3.one;

            FitToDisplay(instance, slot, 1.75f);
            AddSelectionCollider(instance);
            AssetDatabase.DeleteAsset("Assets/Artifacts/TutankhamunMask/Materials/Mask Rear Backing.asset");
            AssetDatabase.DeleteAsset("Assets/Artifacts/TutankhamunMask/Materials/Mask Rear Backing URP.mat");

            Exhibit exhibit = instance.GetComponent<Exhibit>() ?? instance.AddComponent<Exhibit>();
            exhibit.Configure(
                "Tutankhamun's Golden Funerary Mask",
                "New Kingdom, 18th Dynasty, reign of Tutankhamun (c. 1332-1323 BCE)",
                "Gold funerary mask associated with Tutankhamun. This digital asset is an artist reconstruction and not a verified museum scan.",
                "The mask is among the best-known objects associated with Tutankhamun's burial. Interpretive wording should be verified against an approved museum source before release.",
                instance.transform,
                0.72f);
            // Inspect it from the entrance side as well, preserving the same frontal view.
            exhibit.ConfigurePreferredInspectionDirection(Vector3.back);

            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            Debug.Log("Imported Tutankhamun mask installed in the central display case.");
        }

        private static void FitToDisplay(GameObject model, Transform slot, float targetHeight)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < 0.0001f) return;

            float scale = targetHeight / bounds.size.y;
            model.transform.localScale *= scale;

            bounds = model.GetComponentsInChildren<Renderer>(true)[0].bounds;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true).Skip(1)) bounds.Encapsulate(renderer.bounds);
            Vector3 correction = new Vector3(
                slot.position.x - bounds.center.x,
                slot.position.y + 0.02f - bounds.min.y,
                slot.position.z - bounds.center.z);
            model.transform.position += correction;
        }

        private static void AddSelectionCollider(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);

            GameObject proxy = new GameObject("Mask Selection Collider");
            proxy.transform.SetParent(model.transform, false);
            BoxCollider collider = proxy.AddComponent<BoxCollider>();
            collider.center = model.transform.InverseTransformPoint(bounds.center);
            Vector3 scale = model.transform.lossyScale;
            collider.size = new Vector3(
                bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
        }

        private static void AddRearBacking(GameObject model)
        {
            const string backingName = "Mask Full Rear Fill - Conservation Display Insert";
            Transform existing = model.transform.Find(backingName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            Bounds localBounds = CalculateLocalBounds(model);
            if (localBounds.size.sqrMagnitude < 0.000001f) return;

            // The approved 180-degree gallery orientation places the hollow rear on
            // the model's local -Z side. The inset sits inside the shell so it does
            // not change the artifact silhouette or its position in the case.
            float z = localBounds.min.z + localBounds.size.z * 0.025f;
            float radiusX = localBounds.extents.x * 0.97f;
            float radiusY = localBounds.extents.y * 0.97f;
            Vector3 center = new Vector3(localBounds.center.x, localBounds.center.y, z);
            const int segments = 48;
            var vertices = new List<Vector3> { center + new Vector3(0f, 0f, localBounds.size.z * 0.12f) };
            var triangles = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.PI * 2f * i / segments;
                float x = Mathf.Cos(angle) * radiusX;
                float y = Mathf.Sin(angle) * radiusY;
                // A shallow convex insert reads as a supported interior rather than a flat card.
                float dome = localBounds.size.z * 0.035f * (1f - Mathf.Abs(Mathf.Sin(angle)) * 0.25f);
                vertices.Add(center + new Vector3(x, y, dome));
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles.Add(0); triangles.Add(next + 1); triangles.Add(i + 1);
            }

            Mesh mesh = new Mesh { name = "Tutankhamun Mask Rear Backing Mesh" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            const string assetFolder = "Assets/Artifacts/TutankhamunMask/Materials";
            if (!AssetDatabase.IsValidFolder(assetFolder))
                AssetDatabase.CreateFolder("Assets/Artifacts/TutankhamunMask", "Materials");
            const string meshPath = assetFolder + "/Mask Rear Backing.asset";
            Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (savedMesh == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
                savedMesh = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, savedMesh);
                Object.DestroyImmediate(mesh);
            }

            const string materialPath = assetFolder + "/Mask Rear Backing URP.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "Mask Rear Backing URP"
                };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetColor("_BaseColor", new Color(0.23f, 0.14f, 0.045f, 1f));
            material.SetFloat("_Metallic", 0.72f);
            material.SetFloat("_Smoothness", 0.32f);
            EditorUtility.SetDirty(material);

            GameObject backing = new GameObject(backingName, typeof(MeshFilter), typeof(MeshRenderer));
            backing.transform.SetParent(model.transform, false);
            backing.GetComponent<MeshFilter>().sharedMesh = savedMesh;
            backing.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Bounds CalculateLocalBounds(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true)
                .Where(item => !item.name.StartsWith("Mask Rear Backing"))
                .ToArray();
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);

            bool found = false;
            Bounds local = new Bounds();
            foreach (Renderer renderer in renderers)
            {
                Bounds world = renderer.bounds;
                Vector3 min = world.min;
                Vector3 max = world.max;
                for (int x = 0; x < 2; x++)
                for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z);
                    Vector3 point = model.transform.InverseTransformPoint(corner);
                    if (!found) { local = new Bounds(point, Vector3.zero); found = true; }
                    else local.Encapsulate(point);
                }
            }
            return local;
        }
    }
}
#endif
