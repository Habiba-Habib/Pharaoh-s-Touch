#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PharaohsTouch.Editor
{
    /// <summary>
    /// Adds professional display cases and licensed-model import slots without
    /// altering the Stage 2 architecture. It never generates artifact stand-ins.
    /// </summary>
    public static class Stage3ArtifactCaseBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string RootName = "06 - Stage 3 Display Cases and Artifact Slots";
        private const string MaterialFolder = "Assets/Materials/TutankhamunGallery";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly Color Ivory = new Color(0.94f, 0.88f, 0.74f);
        private static readonly Color Gold = new Color(0.72f, 0.51f, 0.24f);


        [InitializeOnLoadMethod]
        private static void AddCasesWhenStageThreeIsMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    return;
                }

                Scene scene = SceneManager.GetActiveScene();
                bool architectureExists = scene.GetRootGameObjects().Any(item => item.name == "Tutankhamun Gallery - Stage 2 Architecture");
                bool casesExist = scene.GetRootGameObjects().Any(item => item.name == RootName);
                if (scene.path == ScenePath && architectureExists && !casesExist)
                {
                    BuildCases();
                }
            };
        }


        [MenuItem("Tools/Pharaoh's Touch/Build Stage 3 Display Cases")]
        public static void BuildCases()
        {
            Scene scene = SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == RootName)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            SetStageTwoZoneLabelsVisible(false);

            Material baseMaterial = LoadMaterial("Museum Charcoal Stage 2.mat");
            Material trimMaterial = LoadMaterial("Muted Architectural Gold.mat");
            Material labelMaterial = LoadMaterial("Gallery Signage.mat");
            Material glassMaterial = CreateOrUpdateGlassMaterial();

            GameObject rootObject = new GameObject(RootName);

            CreateExhibit(
                rootObject.transform,
                "CentralMaskExhibit",
                new Vector3(0f, 0f, -0.4f),
                new Vector3(3.35f, 3.8f, 3.35f),
                "TUTANKHAMUN'S GOLDEN MASK",
                "New Kingdom, Dynasty 18 · reign of Tutankhamun",
                "Gold funerary mask placed over the king's mummy. Licensed 3D model pending import.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial,
                true);

            CreateExhibit(
                rootObject.transform,
                "GoldenThroneExhibit",
                new Vector3(6.05f, 0f, -5.0f),
                new Vector3(4.15f, 3.55f, 4.15f),
                "THE GOLDEN THRONE",
                "New Kingdom, Dynasty 18 · reign of Tutankhamun",
                "Gilded royal seating with inlaid decoration. Verified reproduction model pending import.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial);

            CreateExhibit(
                rootObject.transform,
                "RoyalChariotExhibit",
                new Vector3(5.55f, 0f, 6.15f),
                new Vector3(5.55f, 3.15f, 4.45f),
                "ROYAL CHARIOT",
                "New Kingdom, Dynasty 18 · tomb of Tutankhamun",
                "Dismantled chariots were found in the tomb's antechamber. Suitable full model still pending.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial);

            CreateExhibit(
                rootObject.transform,
                "JewelryExhibit",
                new Vector3(-6.05f, 0f, -5.0f),
                new Vector3(4.15f, 1.85f, 3.65f),
                "ROYAL JEWELRY & AMULETS",
                "New Kingdom, Dynasty 18 · reign of Tutankhamun",
                "Protective jewelry and amulets accompanied the royal burial. Licensed models pending import.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial);

            CreateExhibit(
                rootObject.transform,
                "CanopicShrineExhibit",
                new Vector3(0f, 0f, 9.6f),
                new Vector3(4.65f, 3.85f, 3.65f),
                "THE CANOPIC SHRINE",
                "New Kingdom, Dynasty 18 · reign of Tutankhamun",
                "A gilded shrine protected the king's alabaster canopic chest. Exact model still pending.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial);

            CreateExhibit(
                rootObject.transform,
                "UshabtiExhibit",
                new Vector3(-5.75f, 0f, 6.15f),
                new Vector3(5.05f, 2.55f, 3.75f),
                "USHABTI & FUNERARY FIGURES",
                "New Kingdom and later examples · verify each imported object",
                "Funerary figures were intended to perform work for the deceased in the afterlife. Models pending.",
                baseMaterial, trimMaterial, glassMaterial, labelMaterial);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = rootObject;
            Debug.Log("Stage 3 display cases created. All artifact model slots remain pending licensed downloads.");
        }

        private static void CreateExhibit(
            Transform parent,
            string name,
            Vector3 center,
            Vector3 caseSize,
            string title,
            string period,
            string description,
            Material baseMaterial,
            Material trimMaterial,
            Material glassMaterial,
            Material labelMaterial,
            bool focal = false)
        {
            Transform exhibit = CreateGroup(parent, name);
            exhibit.position = center;

            Transform caseRoot = CreateGroup(exhibit, "Professional Display Case");
            float baseHeight = focal ? 0.72f : 0.58f;
            float glassBottom = baseHeight + 0.10f;
            float glassHeight = caseSize.y - glassBottom;
            float panelThickness = 0.035f;

            CreateCube("Display Base", caseRoot, new Vector3(0f, baseHeight * 0.5f, 0f), new Vector3(caseSize.x, baseHeight, caseSize.z), baseMaterial);
            CreateCube("Gold Base Reveal", caseRoot, new Vector3(0f, baseHeight + 0.035f, 0f), new Vector3(caseSize.x + 0.10f, 0.07f, caseSize.z + 0.10f), trimMaterial, false);
            CreateCube("Interior Artifact Deck", caseRoot, new Vector3(0f, baseHeight + 0.105f, 0f), new Vector3(caseSize.x - 0.24f, 0.08f, caseSize.z - 0.24f), labelMaterial, false);

            float sideY = glassBottom + glassHeight * 0.5f;
            CreateCube("Glass Front", caseRoot, new Vector3(0f, sideY, -caseSize.z * 0.5f), new Vector3(caseSize.x, glassHeight, panelThickness), glassMaterial, false);
            CreateCube("Glass Back", caseRoot, new Vector3(0f, sideY, caseSize.z * 0.5f), new Vector3(caseSize.x, glassHeight, panelThickness), glassMaterial, false);
            CreateCube("Glass Left", caseRoot, new Vector3(-caseSize.x * 0.5f, sideY, 0f), new Vector3(panelThickness, glassHeight, caseSize.z), glassMaterial, false);
            CreateCube("Glass Right", caseRoot, new Vector3(caseSize.x * 0.5f, sideY, 0f), new Vector3(panelThickness, glassHeight, caseSize.z), glassMaterial, false);
            CreateCube("Glass Top", caseRoot, new Vector3(0f, glassBottom + glassHeight, 0f), new Vector3(caseSize.x, panelThickness, caseSize.z), glassMaterial, false);

            CreateEdgeFrames(caseRoot, caseSize, glassBottom, glassHeight, trimMaterial);
            CreateIntegratedCaseLight(caseRoot, caseSize, glassBottom + glassHeight - 0.10f, focal);

            Transform importSlot = CreateGroup(exhibit, "ARTIFACT MODEL SLOT - PENDING LICENSED IMPORT");
            importSlot.localPosition = new Vector3(0f, baseHeight + 0.16f, 0f);
            GameObject instructions = new GameObject("Place verified FBX or OBJ prefab here");
            instructions.transform.SetParent(importSlot, false);

            CreateInformationLabel(exhibit, caseSize, title, period, description, labelMaterial, trimMaterial);
        }

        private static void CreateEdgeFrames(Transform parent, Vector3 size, float bottom, float height, Material gold)
        {
            float y = bottom + height * 0.5f;
            float x = size.x * 0.5f;
            float z = size.z * 0.5f;
            foreach (float sx in new[] { -x, x })
            {
                foreach (float sz in new[] { -z, z })
                {
                    CreateCube("Slim Gold Case Upright", parent, new Vector3(sx, y, sz), new Vector3(0.035f, height, 0.035f), gold, false);
                }
            }
        }

        private static void CreateIntegratedCaseLight(Transform parent, Vector3 size, float y, bool focal)
        {
            GameObject lightObject = new GameObject("Integrated Warm Case Light", typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = new Vector3(0f, y, 0f);
            lightObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(1f, 0.84f, 0.66f);
            light.intensity = focal ? 90f : 55f;
            light.range = Mathf.Max(size.y + 1f, 4f);
            light.spotAngle = 72f;
            light.innerSpotAngle = 48f;
            light.shadows = LightShadows.None;
        }

        private static void CreateInformationLabel(
            Transform parent,
            Vector3 caseSize,
            string title,
            string period,
            string description,
            Material backing,
            Material gold)
        {
            float width = Mathf.Min(caseSize.x, 4.8f);
            Vector3 position = new Vector3(0f, 0.78f, -caseSize.z * 0.5f - 0.16f);
            CreateCube("Artifact Information Plaque", parent, position, new Vector3(width, 1.12f, 0.09f), backing, false);
            CreateCube("Plaque Gold Rule", parent, position + new Vector3(0f, -0.45f, -0.055f), new Vector3(width - 0.28f, 0.035f, 0.025f), gold, false);

            TextMeshPro text = CreateText(parent, "Artifact Label Text", $"{title}\n{period}\n{description}", new Vector2(width - 0.30f, 0.94f));
            text.transform.localPosition = position + new Vector3(0f, 0.03f, -0.065f);
        }

        private static TextMeshPro CreateText(Transform parent, string name, string value, Vector2 size)
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            if (font == null)
            {
                throw new InvalidOperationException("TextMeshPro Essentials must be imported before building Stage 3 cases.");
            }

            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
            textObject.transform.SetParent(parent, false);
            TextMeshPro text = textObject.GetComponent<TextMeshPro>();
            text.font = font;
            text.text = value;
            text.fontSize = 1.35f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.56f;
            text.fontSizeMax = 1.35f;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ivory;
            text.rectTransform.sizeDelta = size;
            return text;
        }

        private static Material CreateOrUpdateGlassMaterial()
        {
            string path = MaterialFolder + "/Museum Case Glass Stage 3.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (material == null)
            {
                material = new Material(shader) { name = "Museum Case Glass Stage 3" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Metallic", 0.05f);
            material.SetFloat("_Smoothness", 0.94f);
            material.SetColor("_BaseColor", new Color(0.70f, 0.83f, 0.87f, 0.14f));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadMaterial(string filename)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + filename);
            if (material == null)
            {
                throw new InvalidOperationException("Required Stage 2 material is missing: " + filename);
            }
            return material;
        }

        private static void SetStageTwoZoneLabelsVisible(bool visible)
        {
            foreach (Transform item in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (item.gameObject.scene.IsValid() && item.name.StartsWith("Zone Label -", StringComparison.Ordinal))
                {
                    item.gameObject.SetActive(visible);
                }
            }
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static GameObject CreateCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collider = true)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            }
            return item;
        }
    }
}
#endif
