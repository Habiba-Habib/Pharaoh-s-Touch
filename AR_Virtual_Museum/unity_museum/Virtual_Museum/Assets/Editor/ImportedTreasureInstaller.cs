#if UNITY_EDITOR
using System.IO;
using System.Linq;
using PharaohsTouch;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PharaohsTouch.Editor
{
    public static class ImportedTreasureInstaller
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";

        [InitializeOnLoadMethod]
        private static void InstallAfterImport()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                    return;

                bool missingInstalledModel =
                    GameObject.Find("Tutankhamun Golden Throne - Imported Model") == null ||
                    GameObject.Find("Tutankhamun Funerary Bed - Imported Model") == null ||
                    GameObject.Find("Tutankhamun Meteoric Dagger - Imported Model") == null ||
                    GameObject.Find("Tutankhamun Canopic Chest - Imported Model") == null ||
                    GameObject.Find("Ushabti Figure - Imported Model") == null;
                if (missingInstalledModel)
                    InstallAll();
            };
        }

        [MenuItem("Tools/Pharaoh's Touch/Install Throne, Bed and Dagger")]
        public static void InstallAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before installing artifact models.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Install(
                "GoldenThroneExhibit",
                "Assets/Artifacts/GoldenThrone/source/converted/golden_throne.obj",
                "Tutankhamun Golden Throne - Imported Model",
                "Assets/Artifacts/GoldenThrone/textures/gltf_embedded_0.jpeg",
                "Tutankhamun's Golden Throne",
                "New Kingdom, 18th Dynasty, reign of Tutankhamun",
                "Decorated ceremonial throne associated with Tutankhamun. Exact object details require source verification.",
                new Vector3(3.25f, 2.65f, 3.25f), false, 1.05f, Vector3.zero);

            Install(
                "RoyalChariotExhibit",
                "Assets/Artifacts/FuneraryBed/source/tutankamon_bed.fbx",
                "Tutankhamun Funerary Bed - Imported Model",
                "Assets/Artifacts/FuneraryBed/textures/gold-scuffed_basecolor.png",
                "Tutankhamun Funerary Bed",
                "New Kingdom, 18th Dynasty, tomb of Tutankhamun",
                "A funerary bed model supplied for the treasure-room display. Identification and interpretation require verification.",
                new Vector3(4.75f, 2.2f, 3.55f), false, 1.35f, Vector3.zero);

            Install(
                "JewelryExhibit",
                "Assets/Artifacts/MeteoricDagger/source/model/model/model.dae",
                "Tutankhamun Meteoric Dagger - Imported Model",
                "Assets/Artifacts/MeteoricDagger/textures/1001_albedo.jpeg",
                "Tutankhamun's Meteoric-Iron Dagger",
                "New Kingdom, 18th Dynasty, c. 14th century BCE",
                "Iron-bladed dagger associated with Tutankhamun. Detailed wording and dating require verification against an approved source.",
                new Vector3(3.2f, 0.72f, 2.8f), true, 0.85f, Vector3.zero);

            Install(
                "CanopicShrineExhibit",
                "Assets/Artifacts/CanopicChest/source/model/Canopic Chest Tutankhamun2.fbx",
                "Tutankhamun Canopic Chest - Imported Model",
                "Assets/Artifacts/CanopicChest/textures/Canopic_Chest_Tutankhamun2.jpg",
                "Canopic Chest of Tutankhamun",
                "New Kingdom, 18th Dynasty, reign of Tutankhamun",
                "A chest made to contain the king's internal organs after mummification. This digital model and wording require final curatorial verification.",
                new Vector3(3.65f, 2.75f, 2.85f), false, 1.05f, Vector3.zero);

            Install(
                "UshabtiExhibit",
                "Assets/Artifacts/Ushabti/source/model.obj",
                "Ushabti Figure - Imported Model",
                "Assets/Artifacts/Ushabti/source/model.jpg",
                "Ushabti Figure",
                "Exact date and provenance of the supplied model are unverified",
                "A funerary figure of the type placed in Egyptian tombs to serve the deceased in the afterlife. The exact identity of this supplied model remains unverified.",
                new Vector3(2.05f, 1.75f, 1.75f), false, 0.82f, new Vector3(180f, 180f, 0f));

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Throne, funerary bed, meteoric dagger, canopic chest and ushabti installed in TutankhamunGallery.");
        }

        [MenuItem("Tools/Pharaoh's Touch/Focus Ushabti")]
        public static void FocusUshabti()
        {
            GameObject ushabti = GameObject.Find("Ushabti Figure - Imported Model");
            if (ushabti == null)
            {
                InstallAll();
                ushabti = GameObject.Find("Ushabti Figure - Imported Model");
            }
            if (ushabti == null) { Debug.LogError("Ushabti could not be found after installation."); return; }
            Selection.activeGameObject = ushabti;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Ushabti selected and framed in the Scene view.");
        }

        [MenuItem("Tools/Pharaoh's Touch/Focus Canopic Chest")]
        public static void FocusCanopicChest()
        {
            GameObject canopic = GameObject.Find("Tutankhamun Canopic Chest - Imported Model");
            if (canopic == null)
            {
                InstallAll();
                canopic = GameObject.Find("Tutankhamun Canopic Chest - Imported Model");
            }
            if (canopic == null) { Debug.LogError("Canopic chest could not be found after installation."); return; }
            Selection.activeGameObject = canopic;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Canopic chest selected and framed in the Scene view.");
        }

        private static void Install(
            string exhibitRootName, string modelPath, string installedName, string baseTexturePath,
            string artifactName, string period, string description, Vector3 maximumSize,
            bool layLongestAxisFlat, float inspectionRadius, Vector3 orientationEuler)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            GameObject exhibitRoot = GameObject.Find(exhibitRootName);
            Transform slot = exhibitRoot?.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(item => item.name.StartsWith("ARTIFACT MODEL SLOT"));
            if (source == null || slot == null)
            {
                Debug.LogError($"Could not install {artifactName}. Model or exhibit slot is missing: {modelPath}");
                return;
            }

            foreach (Transform child in slot.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("TEMP TEST VOLUME") || child.name == installedName ||
                    (installedName == "Ushabti Figure - Imported Model" && child.name == "Ushabti Figures - Repeated Temporary Display"))
                    Object.DestroyImmediate(child.gameObject);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, slot);
            instance.name = installedName;
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(orientationEuler));
            instance.transform.localScale = Vector3.one;

            if (layLongestAxisFlat)
            {
                Bounds initial = CalculateBounds(instance);
                if (initial.size.y >= initial.size.x && initial.size.y >= initial.size.z)
                    instance.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            FitInsideDisplay(instance, slot, maximumSize);
            AssignUrpMaterial(instance, artifactName, baseTexturePath);
            AddSelectionCollider(instance);

            Exhibit exhibit = instance.GetComponent<Exhibit>() ?? instance.AddComponent<Exhibit>();
            exhibit.Configure(
                artifactName,
                period,
                description,
                "Interpretation is provisional until the supplied asset and historical text are verified against an approved museum source.",
                instance.transform,
                inspectionRadius);

            TextMeshPro plaque = exhibitRoot.GetComponentsInChildren<TextMeshPro>(true)
                .FirstOrDefault(item => item.name == "Artifact Label Text");
            if (plaque != null)
                plaque.text = $"{artifactName.ToUpperInvariant()}\n{period}\n{description}";
        }

        private static void FitInsideDisplay(GameObject model, Transform slot, Vector3 maximumSize)
        {
            Bounds bounds = CalculateBounds(model);
            if (bounds.size.sqrMagnitude < 0.000001f) return;
            float scale = Mathf.Min(
                maximumSize.x / Mathf.Max(bounds.size.x, 0.0001f),
                maximumSize.y / Mathf.Max(bounds.size.y, 0.0001f),
                maximumSize.z / Mathf.Max(bounds.size.z, 0.0001f));
            model.transform.localScale *= scale;
            bounds = CalculateBounds(model);
            model.transform.position += new Vector3(
                slot.position.x - bounds.center.x,
                slot.position.y + 0.02f - bounds.min.y,
                slot.position.z - bounds.center.z);
        }

        private static Bounds CalculateBounds(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.zero);
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void AssignUrpMaterial(GameObject model, string artifactName, string baseTexturePath)
        {
            string folder = $"Assets/Artifacts/{SanitizeName(artifactName)}/Materials";
            // Keep generated project materials together even when the source archive folder has another name.
            folder = "Assets/Materials/Imported Artifacts";
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Materials", "Imported Artifacts");
            string materialPath = $"{folder}/{SanitizeName(artifactName)} URP.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            Texture2D baseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTexturePath);
            material.SetTexture("_BaseMap", baseTexture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", artifactName.Contains("Dagger") ? 0.72f : 0.48f);
            material.SetFloat("_Smoothness", artifactName.Contains("Dagger") ? 0.58f : 0.42f);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
            EditorUtility.SetDirty(material);
        }

        private static string SanitizeName(string value)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
            return value;
        }

        private static void AddSelectionCollider(GameObject model)
        {
            Bounds bounds = CalculateBounds(model);
            GameObject proxy = new GameObject("Artifact Selection Collider");
            proxy.transform.SetParent(model.transform, false);
            BoxCollider collider = proxy.AddComponent<BoxCollider>();
            collider.center = model.transform.InverseTransformPoint(bounds.center);
            Vector3 scale = model.transform.lossyScale;
            collider.size = new Vector3(
                bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
        }
    }
}
#endif
