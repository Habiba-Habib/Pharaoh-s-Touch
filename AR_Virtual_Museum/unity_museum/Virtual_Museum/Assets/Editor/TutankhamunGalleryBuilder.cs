#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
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
    /// Builds the Stage 2 architectural environment for Tutankhamun's Treasure Room.
    /// The generated scene intentionally contains no artifact stand-ins.
    /// </summary>
    public static class TutankhamunGalleryBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string MaterialFolder = "Assets/Materials/TutankhamunGallery";
        private const string TmpegFontAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string GeneratedRootName = "Tutankhamun Gallery - Stage 2 Architecture";

        private static readonly Color Sandstone = new Color(0.63f, 0.51f, 0.37f);
        private static readonly Color PaleSandstone = new Color(0.79f, 0.70f, 0.57f);
        private static readonly Color Charcoal = new Color(0.075f, 0.067f, 0.062f);
        private static readonly Color DarkBrown = new Color(0.13f, 0.095f, 0.065f);
        private static readonly Color MutedGold = new Color(0.63f, 0.44f, 0.20f);
        private static readonly Color WarmIvory = new Color(0.92f, 0.86f, 0.73f);
        private static readonly Color WarmLight = new Color(1.0f, 0.78f, 0.52f);

        private sealed class GalleryMaterials
        {
            public Material Sandstone;
            public Material SandstoneLight;
            public Material SandstoneDark;
            public Material Charcoal;
            public Material DarkBrown;
            public Material Gold;
            public Material FloorStone;
            public Material FloorInset;
            public Material Ceiling;
            public Material EmissiveGold;
            public Material Signage;
        }

        [InitializeOnLoadMethod]
        private static void BuildEmptyStageTwoSceneOnce()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    return;
                }

                Scene scene = SceneManager.GetActiveScene();
                bool alreadyBuilt = scene.GetRootGameObjects().Any(item => item.name == GeneratedRootName);
                if (scene.path == ScenePath && !alreadyBuilt)
                {
                    BuildGallery();
                }
            };
        }

        [MenuItem("Tools/Pharaoh's Touch/Build Stage 2 Tutankhamun Gallery")]
        public static void BuildGallery()
        {
            Scene scene = OpenTargetScene();
            RemovePreviousGeneration(scene);
            EnsureFolder(MaterialFolder);

            GalleryMaterials materials = CreateMaterials();
            GameObject root = new GameObject(GeneratedRootName);

            Transform architecture = CreateGroup(root.transform, "01 - Architecture");
            Transform floor = CreateGroup(architecture, "Floor and Inlays");
            Transform walls = CreateGroup(architecture, "Walls and Entrance");
            Transform ceiling = CreateGroup(architecture, "Ceiling and Coffers");
            Transform details = CreateGroup(architecture, "Columns and Wall Details");
            Transform zones = CreateGroup(root.transform, "02 - Exhibition Zones (Empty)");
            Transform lighting = CreateGroup(root.transform, "03 - Lighting");
            Transform identity = CreateGroup(root.transform, "04 - Gallery Identity and Labels");
            Transform systems = CreateGroup(root.transform, "05 - Preview and Navigation");

            BuildFloor(floor, materials);
            BuildWallsAndEntrance(walls, materials);
            BuildCeiling(ceiling, materials);
            BuildArchitecturalDetails(details, materials);
            BuildExhibitionZones(zones, identity, materials);
            BuildIdentity(identity, materials);
            BuildLighting(lighting, materials);
            BuildPreviewCamera(systems);
            ConfigureSceneLighting();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings();
            Selection.activeGameObject = GameObject.Find("Gallery Preview Camera");
            Debug.Log("Stage 2 Tutankhamun Gallery architecture generated successfully.");
        }

        private static Scene OpenTargetScene()
        {
            Scene current = SceneManager.GetActiveScene();
            if (current.path == ScenePath)
            {
                return current;
            }

            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static void RemovePreviousGeneration(Scene scene)
        {
            foreach (GameObject item in scene.GetRootGameObjects())
            {
                if (item.name == GeneratedRootName)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }
        }

        private static GalleryMaterials CreateMaterials()
        {
            return new GalleryMaterials
            {
                Sandstone = CreateOrUpdateMaterial("Sandstone Architectural", Sandstone, 0f, 0.28f),
                SandstoneLight = CreateOrUpdateMaterial("Sandstone Highlight", PaleSandstone, 0f, 0.34f),
                SandstoneDark = CreateOrUpdateMaterial("Sandstone Shadow", new Color(0.35f, 0.27f, 0.19f), 0f, 0.26f),
                Charcoal = CreateOrUpdateMaterial("Museum Charcoal Stage 2", Charcoal, 0.05f, 0.48f),
                DarkBrown = CreateOrUpdateMaterial("Museum Dark Brown", DarkBrown, 0.02f, 0.37f),
                Gold = CreateOrUpdateMaterial("Muted Architectural Gold", MutedGold, 0.68f, 0.67f),
                FloorStone = CreateOrUpdateMaterial("Warm Limestone Floor", new Color(0.47f, 0.40f, 0.32f), 0f, 0.42f),
                FloorInset = CreateOrUpdateMaterial("Charcoal Floor Inset", new Color(0.095f, 0.083f, 0.075f), 0.05f, 0.55f),
                Ceiling = CreateOrUpdateMaterial("Gallery Ceiling", new Color(0.115f, 0.09f, 0.068f), 0f, 0.30f),
                EmissiveGold = CreateOrUpdateMaterial("Warm Gold Light Strip", new Color(0.39f, 0.25f, 0.10f), 0.25f, 0.65f, new Color(1.0f, 0.46f, 0.13f) * 1.8f),
                Signage = CreateOrUpdateMaterial("Gallery Signage", new Color(0.055f, 0.05f, 0.048f), 0.05f, 0.48f)
            };
        }

        private static Material CreateOrUpdateMaterial(
            string name,
            Color color,
            float metallic,
            float smoothness,
            Color? emission = null)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("The URP Lit shader is unavailable. Confirm that Universal Render Pipeline is active.");
            }

            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildFloor(Transform parent, GalleryMaterials m)
        {
            CreateCube("Structural Floor", parent, new Vector3(0f, -0.22f, 0f), new Vector3(20.6f, 0.42f, 26.6f), m.FloorStone);
            CreateCube("Central Charcoal Processional Inset", parent, new Vector3(0f, 0.012f, 0.6f), new Vector3(5.6f, 0.045f, 23.8f), m.FloorInset, false);
            CreateCube("Entrance Threshold", parent, new Vector3(0f, 0.035f, -12.62f), new Vector3(5.4f, 0.09f, 0.72f), m.Gold, false);
            CreateCube("Back Focal Threshold", parent, new Vector3(0f, 0.035f, 11.65f), new Vector3(7.2f, 0.07f, 0.24f), m.Gold, false);

            foreach (float x in new[] { -3.0f, 3.0f })
            {
                CreateCube("Long Gold Floor Line", parent, new Vector3(x, 0.04f, 0.6f), new Vector3(0.055f, 0.035f, 23.8f), m.Gold, false);
            }

            for (int z = -10; z <= 10; z += 4)
            {
                CreateCube($"Cross Floor Joint {z}", parent, new Vector3(0f, 0.042f, z), new Vector3(19.4f, 0.025f, 0.035f), m.SandstoneDark, false);
            }

            // Restrained diamond geometry creates an Egyptian-inspired processional rhythm.
            for (int z = -9; z <= 9; z += 3)
            {
                CreateCube($"Diamond Inlay Left {z}", parent, new Vector3(-4.85f, 0.055f, z), new Vector3(0.86f, 0.025f, 0.07f), m.Gold, false, Quaternion.Euler(0f, 45f, 0f));
                CreateCube($"Diamond Inlay Right {z}", parent, new Vector3(4.85f, 0.055f, z), new Vector3(0.86f, 0.025f, 0.07f), m.Gold, false, Quaternion.Euler(0f, -45f, 0f));
            }

            CreatePerimeterFloorBorder(parent, m.Gold);
        }

        private static void CreatePerimeterFloorBorder(Transform parent, Material gold)
        {
            CreateCube("Perimeter Gold Border Left", parent, new Vector3(-9.42f, 0.045f, 0f), new Vector3(0.07f, 0.03f, 25.4f), gold, false);
            CreateCube("Perimeter Gold Border Right", parent, new Vector3(9.42f, 0.045f, 0f), new Vector3(0.07f, 0.03f, 25.4f), gold, false);
            CreateCube("Perimeter Gold Border Front", parent, new Vector3(0f, 0.045f, -12.67f), new Vector3(18.9f, 0.03f, 0.07f), gold, false);
            CreateCube("Perimeter Gold Border Back", parent, new Vector3(0f, 0.045f, 12.67f), new Vector3(18.9f, 0.03f, 0.07f), gold, false);
        }

        private static void BuildWallsAndEntrance(Transform parent, GalleryMaterials m)
        {
            CreateCube("Left Exterior Wall", parent, new Vector3(-10.15f, 3.5f, 0f), new Vector3(0.4f, 7f, 26.4f), m.Sandstone);
            CreateCube("Right Exterior Wall", parent, new Vector3(10.15f, 3.5f, 0f), new Vector3(0.4f, 7f, 26.4f), m.Sandstone);
            CreateCube("Back Exterior Wall", parent, new Vector3(0f, 3.5f, 13.15f), new Vector3(20.6f, 7f, 0.4f), m.Sandstone);

            CreateCube("Front Wall Left Wing", parent, new Vector3(-6.45f, 3.5f, -13.15f), new Vector3(7.7f, 7f, 0.4f), m.Sandstone);
            CreateCube("Front Wall Right Wing", parent, new Vector3(6.45f, 3.5f, -13.15f), new Vector3(7.7f, 7f, 0.4f), m.Sandstone);
            CreateCube("Front Wall Entrance Lintel", parent, new Vector3(0f, 6.02f, -13.15f), new Vector3(5.2f, 1.96f, 0.4f), m.Sandstone);

            Transform entrance = CreateGroup(parent, "Main Entrance Frame");
            CreateCube("Entrance Left Pier", entrance, new Vector3(-2.82f, 2.55f, -13.0f), new Vector3(0.48f, 5.1f, 0.72f), m.SandstoneLight);
            CreateCube("Entrance Right Pier", entrance, new Vector3(2.82f, 2.55f, -13.0f), new Vector3(0.48f, 5.1f, 0.72f), m.SandstoneLight);
            CreateCube("Entrance Gold Reveal Left", entrance, new Vector3(-2.54f, 2.55f, -12.72f), new Vector3(0.08f, 5.08f, 0.12f), m.Gold, false);
            CreateCube("Entrance Gold Reveal Right", entrance, new Vector3(2.54f, 2.55f, -12.72f), new Vector3(0.08f, 5.08f, 0.12f), m.Gold, false);
            CreateCube("Entrance Header", entrance, new Vector3(0f, 5.22f, -12.95f), new Vector3(6.35f, 0.48f, 0.75f), m.SandstoneLight);
            CreateCube("Entrance Header Gold Line", entrance, new Vector3(0f, 5.03f, -12.52f), new Vector3(5.25f, 0.07f, 0.08f), m.Gold, false);

            Transform backFocal = CreateGroup(parent, "Back Wall Canopic Shrine Recess");
            CreateCube("Focal Charcoal Recess", backFocal, new Vector3(0f, 3.28f, 12.91f), new Vector3(7.8f, 5.7f, 0.12f), m.Charcoal, false);
            CreateCube("Focal Recess Left Border", backFocal, new Vector3(-4.05f, 3.28f, 12.72f), new Vector3(0.22f, 5.95f, 0.32f), m.Gold, false);
            CreateCube("Focal Recess Right Border", backFocal, new Vector3(4.05f, 3.28f, 12.72f), new Vector3(0.22f, 5.95f, 0.32f), m.Gold, false);
            CreateCube("Focal Recess Header", backFocal, new Vector3(0f, 6.27f, 12.72f), new Vector3(8.32f, 0.22f, 0.32f), m.Gold, false);
        }

        private static void BuildCeiling(Transform parent, GalleryMaterials m)
        {
            CreateCube("Main Ceiling Slab", parent, new Vector3(0f, 7.18f, 0f), new Vector3(20.6f, 0.36f, 26.6f), m.Ceiling);

            CreateCube("Ceiling Perimeter Left", parent, new Vector3(-8.95f, 6.82f, 0f), new Vector3(1.15f, 0.45f, 25.5f), m.SandstoneDark);
            CreateCube("Ceiling Perimeter Right", parent, new Vector3(8.95f, 6.82f, 0f), new Vector3(1.15f, 0.45f, 25.5f), m.SandstoneDark);
            CreateCube("Ceiling Perimeter Front", parent, new Vector3(0f, 6.82f, -12.15f), new Vector3(16.8f, 0.45f, 1.0f), m.SandstoneDark);
            CreateCube("Ceiling Perimeter Back", parent, new Vector3(0f, 6.82f, 12.15f), new Vector3(16.8f, 0.45f, 1.0f), m.SandstoneDark);

            Transform centralCoffer = CreateGroup(parent, "Central Recessed Ceiling");
            CreateCube("Coffer Interior", centralCoffer, new Vector3(0f, 6.96f, 0.3f), new Vector3(13.8f, 0.12f, 19.9f), m.Charcoal, false);
            CreateCube("Coffer Left Beam", centralCoffer, new Vector3(-7.05f, 6.68f, 0.3f), new Vector3(0.4f, 0.46f, 20.4f), m.Gold, false);
            CreateCube("Coffer Right Beam", centralCoffer, new Vector3(7.05f, 6.68f, 0.3f), new Vector3(0.4f, 0.46f, 20.4f), m.Gold, false);
            CreateCube("Coffer Front Beam", centralCoffer, new Vector3(0f, 6.68f, -9.9f), new Vector3(14.5f, 0.46f, 0.4f), m.Gold, false);
            CreateCube("Coffer Back Beam", centralCoffer, new Vector3(0f, 6.68f, 10.5f), new Vector3(14.5f, 0.46f, 0.4f), m.Gold, false);

            foreach (float z in new[] { -6.4f, -2.0f, 2.4f, 6.8f })
            {
                CreateCube($"Coffer Cross Beam {z:0.0}", centralCoffer, new Vector3(0f, 6.73f, z), new Vector3(14.1f, 0.30f, 0.20f), m.DarkBrown, false);
            }

            CreateCube("Recessed Light Strip Left", parent, new Vector3(-7.38f, 6.55f, 0.3f), new Vector3(0.08f, 0.08f, 20.1f), m.EmissiveGold, false);
            CreateCube("Recessed Light Strip Right", parent, new Vector3(7.38f, 6.55f, 0.3f), new Vector3(0.08f, 0.08f, 20.1f), m.EmissiveGold, false);
        }

        private static void BuildArchitecturalDetails(Transform parent, GalleryMaterials m)
        {
            foreach (float x in new[] { -8.75f, 8.75f })
            {
                foreach (float z in new[] { -8.2f, -1.0f, 6.2f })
                {
                    CreateColumn(parent, new Vector3(x, 0f, z), m);
                }
            }

            Transform panels = CreateGroup(parent, "Decorative Sandstone Wall Panels");
            foreach (float z in new[] { -9.0f, -4.8f, -0.6f, 3.6f, 7.8f })
            {
                CreateWallPanel(panels, new Vector3(-9.91f, 3.2f, z), Quaternion.Euler(0f, 90f, 0f), m, $"Left Wall Panel {z:0.0}");
                CreateWallPanel(panels, new Vector3(9.91f, 3.2f, z), Quaternion.Euler(0f, -90f, 0f), m, $"Right Wall Panel {z:0.0}");
            }

            Transform geometric = CreateGroup(parent, "Restrained Egyptian Geometric Friezes");
            CreateGeometricFrieze(geometric, new Vector3(0f, 5.72f, 12.69f), 7, m, "Back Wall Geometric Frieze");
            CreateGeometricFrieze(geometric, new Vector3(0f, 5.72f, -12.69f), 5, m, "Entrance Geometric Frieze", true);
        }

        private static void CreateColumn(Transform parent, Vector3 position, GalleryMaterials m)
        {
            Transform column = CreateGroup(parent, $"Architectural Column {position.x:0.0} {position.z:0.0}");
            CreateCylinder("Column Base", column, position + Vector3.up * 0.18f, new Vector3(0.78f, 0.18f, 0.78f), m.SandstoneDark);
            CreateCylinder("Gold Base Ring", column, position + Vector3.up * 0.43f, new Vector3(0.64f, 0.08f, 0.64f), m.Gold, false);
            CreateCylinder("Fluted Sandstone Shaft", column, position + Vector3.up * 3.2f, new Vector3(0.48f, 2.72f, 0.48f), m.SandstoneLight);
            CreateCylinder("Gold Neck Ring", column, position + Vector3.up * 5.94f, new Vector3(0.60f, 0.10f, 0.60f), m.Gold, false);
            CreateCylinder("Lotus Capital", column, position + Vector3.up * 6.18f, new Vector3(0.78f, 0.22f, 0.78f), m.Sandstone);
            CreateCube("Capital Abacus", column, position + Vector3.up * 6.48f, new Vector3(1.45f, 0.22f, 1.45f), m.SandstoneDark);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 0.49f);
                CreateCube($"Shaft Flute {i + 1}", column, position + Vector3.up * 3.2f + offset, new Vector3(0.06f, 5.15f, 0.05f), m.SandstoneDark, false, Quaternion.Euler(0f, angle, 0f));
            }
        }

        private static void CreateWallPanel(Transform parent, Vector3 position, Quaternion rotation, GalleryMaterials m, string name)
        {
            Transform panel = CreateGroup(parent, name);
            CreateCube("Inset Panel", panel, position, new Vector3(3.15f, 4.0f, 0.10f), m.SandstoneDark, false, rotation);
            CreateCube("Inner Charcoal Field", panel, position + rotation * new Vector3(0f, 0f, -0.07f), new Vector3(2.65f, 3.48f, 0.06f), m.Charcoal, false, rotation);
            CreateCube("Gold Vertical Accent", panel, position + rotation * new Vector3(-1.10f, 0f, -0.12f), new Vector3(0.07f, 2.85f, 0.04f), m.Gold, false, rotation);
        }

        private static void CreateGeometricFrieze(Transform parent, Vector3 center, int diamonds, GalleryMaterials m, string name, bool faceInward = false)
        {
            Transform frieze = CreateGroup(parent, name);
            float spacing = 0.86f;
            float start = -(diamonds - 1) * spacing * 0.5f;
            Quaternion wallRotation = faceInward ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            for (int i = 0; i < diamonds; i++)
            {
                Vector3 local = new Vector3(start + i * spacing, 0f, 0f);
                CreateCube($"Diamond {i + 1} A", frieze, center + wallRotation * local, new Vector3(0.48f, 0.055f, 0.06f), m.Gold, false, wallRotation * Quaternion.Euler(0f, 0f, 45f));
                CreateCube($"Diamond {i + 1} B", frieze, center + wallRotation * local, new Vector3(0.48f, 0.055f, 0.06f), m.Gold, false, wallRotation * Quaternion.Euler(0f, 0f, -45f));
            }
        }

        private static void BuildExhibitionZones(Transform parent, Transform labels, GalleryMaterials m)
        {
            var zoneData = new[]
            {
                new Zone("01 - Central Mask", "TUTANKHAMUN'S GOLDEN MASK", new Vector3(0f, 0f, -0.4f), new Vector2(4.6f, 4.6f), new Vector3(0f, 0.72f, -3.0f), 0f),
                new Zone("02 - Golden Throne", "THE GOLDEN THRONE", new Vector3(6.05f, 0f, -5.0f), new Vector2(4.5f, 4.8f), new Vector3(4.45f, 0.72f, -6.55f), 0f),
                new Zone("03 - Royal Chariot", "THE ROYAL CHARIOT", new Vector3(5.55f, 0f, 6.15f), new Vector2(6.0f, 5.0f), new Vector3(5.55f, 0.72f, 3.45f), 0f),
                new Zone("04 - Jewelry and Amulets", "ROYAL JEWELRY & AMULETS", new Vector3(-6.05f, 0f, -5.0f), new Vector2(4.5f, 4.8f), new Vector3(-4.45f, 0.72f, -6.55f), 0f),
                new Zone("05 - Canopic Shrine", "THE CANOPIC SHRINE", new Vector3(0f, 0f, 9.6f), new Vector2(5.8f, 4.3f), new Vector3(0f, 0.72f, 7.25f), 0f),
                new Zone("06 - Ushabti Figures", "USHABTI & FUNERARY OBJECTS", new Vector3(-5.75f, 0f, 6.15f), new Vector2(5.6f, 5.0f), new Vector3(-5.75f, 0.72f, 3.45f), 0f)
            };

            foreach (Zone zone in zoneData)
            {
                Transform zoneRoot = CreateGroup(parent, zone.Name);
                zoneRoot.position = zone.Center;
                CreateZoneOutline(zoneRoot, zone.Size, m);
                CreateZoneMarker(zoneRoot, zone.Size, m);
                CreateZoneLabel(labels, zone.Label, zone.LabelPosition, zone.LabelYaw, m);
            }
        }

        private readonly struct Zone
        {
            public Zone(string name, string label, Vector3 center, Vector2 size, Vector3 labelPosition, float labelYaw)
            {
                Name = name;
                Label = label;
                Center = center;
                Size = size;
                LabelPosition = labelPosition;
                LabelYaw = labelYaw;
            }

            public string Name { get; }
            public string Label { get; }
            public Vector3 Center { get; }
            public Vector2 Size { get; }
            public Vector3 LabelPosition { get; }
            public float LabelYaw { get; }
        }

        private static void CreateZoneOutline(Transform parent, Vector2 size, GalleryMaterials m)
        {
            float halfX = size.x * 0.5f;
            float halfZ = size.y * 0.5f;
            CreateCube("Zone Outline Front", parent, new Vector3(0f, 0.065f, -halfZ), new Vector3(size.x, 0.035f, 0.055f), m.Gold, false);
            CreateCube("Zone Outline Back", parent, new Vector3(0f, 0.065f, halfZ), new Vector3(size.x, 0.035f, 0.055f), m.Gold, false);
            CreateCube("Zone Outline Left", parent, new Vector3(-halfX, 0.065f, 0f), new Vector3(0.055f, 0.035f, size.y), m.Gold, false);
            CreateCube("Zone Outline Right", parent, new Vector3(halfX, 0.065f, 0f), new Vector3(0.055f, 0.035f, size.y), m.Gold, false);
        }

        private static void CreateZoneMarker(Transform parent, Vector2 size, GalleryMaterials m)
        {
            CreateCube("Future Display Case Footprint", parent, new Vector3(0f, 0.025f, 0f), new Vector3(size.x - 0.32f, 0.025f, size.y - 0.32f), m.FloorInset, false);
        }

        private static void CreateZoneLabel(Transform parent, string value, Vector3 position, float yaw, GalleryMaterials m)
        {
            Transform sign = CreateGroup(parent, $"Zone Label - {value}");
            CreateCube("Label Backing", sign, position, new Vector3(3.65f, 0.62f, 0.10f), m.Signage, false, Quaternion.Euler(0f, yaw, 0f));
            CreateCube("Label Gold Rule", sign, position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, -0.25f, -0.065f), new Vector3(3.2f, 0.035f, 0.025f), m.Gold, false, Quaternion.Euler(0f, yaw, 0f));
            TextMeshPro text = CreateWorldText($"{value} Text", sign, value, 0.20f, WarmIvory, new Vector2(3.4f, 0.45f));
            text.transform.position = position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -0.065f);
            text.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void BuildIdentity(Transform parent, GalleryMaterials m)
        {
            Transform titleWall = CreateGroup(parent, "Entrance View Title Installation");
            CreateCube("Title Backing", titleWall, new Vector3(0f, 4.65f, 12.62f), new Vector3(8.15f, 2.15f, 0.08f), m.Signage, false);
            CreateCube("Title Gold Rule Top", titleWall, new Vector3(0f, 5.58f, 12.55f), new Vector3(7.65f, 0.05f, 0.035f), m.Gold, false);
            CreateCube("Title Gold Rule Bottom", titleWall, new Vector3(0f, 3.72f, 12.55f), new Vector3(7.65f, 0.05f, 0.035f), m.Gold, false);

            TextMeshPro title = CreateWorldText(
                "Gallery Main Title",
                titleWall,
                "TUTANKHAMUN\nTHE TREASURES OF A PHARAOH",
                0.48f,
                WarmIvory,
                new Vector2(7.65f, 1.12f));
            title.transform.position = new Vector3(0f, 4.86f, 12.50f);
            title.lineSpacing = -8f;

            TextMeshPro subtitle = CreateWorldText(
                "Gallery Subtitle",
                titleWall,
                "EXPLORE THE LEGACY OF THE YOUNG KING",
                0.19f,
                new Color(0.76f, 0.58f, 0.30f),
                new Vector2(6.5f, 0.38f));
            subtitle.transform.position = new Vector3(0f, 3.99f, 12.49f);

            CreateCube("Entrance Interior Identity Band", parent, new Vector3(0f, 5.72f, -12.62f), new Vector3(5.0f, 0.65f, 0.08f), m.Signage, false, Quaternion.Euler(0f, 180f, 0f));
            TextMeshPro entranceText = CreateWorldText("Entrance Interior Title", parent, "TUTANKHAMUN'S TREASURE ROOM", 0.22f, WarmIvory, new Vector2(4.7f, 0.42f));
            entranceText.transform.position = new Vector3(0f, 5.72f, -12.51f);
            entranceText.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private static TextMeshPro CreateWorldText(string name, Transform parent, string value, float size, Color color, Vector2 rectSize)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
            textObject.transform.SetParent(parent, false);
            TextMeshPro text = textObject.GetComponent<TextMeshPro>();
            text.font = GetOrCreateGalleryFont();
            text.text = value;
            text.fontSize = size * 10f;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 4.5f;
            text.fontSizeMax = size * 10f;
            text.fontStyle = FontStyles.SmallCaps;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.rectTransform.sizeDelta = rectSize;
            return text;
        }

        private static TMP_FontAsset GetOrCreateGalleryFont()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpegFontAssetPath);
            }

            if (font == null)
            {
                throw new InvalidOperationException(
                    "TextMeshPro Essentials are required. Use Window > TextMeshPro > Import TMP Essential Resources.");
            }

            return font;
        }

        private static void BuildLighting(Transform parent, GalleryMaterials m)
        {
            Light ambientKey = CreateLight("Soft Architectural Key", parent, LightType.Directional, new Vector3(0f, 5f, -2f), Quaternion.Euler(52f, -28f, 0f), new Color(1f, 0.82f, 0.67f), 0.32f, 30f, 80f);
            ambientKey.shadows = LightShadows.Soft;
            ambientKey.shadowStrength = 0.35f;

            var spotData = new[]
            {
                new Spotlight("Mask Feature Spotlight", new Vector3(0f, 6.45f, -0.4f), new Vector3(0f, 0.6f, -0.4f), 340f, 54f),
                new Spotlight("Throne Spotlight", new Vector3(6.0f, 6.35f, -5.0f), new Vector3(6.0f, 0.7f, -5.0f), 260f, 58f),
                new Spotlight("Chariot Spotlight", new Vector3(5.4f, 6.35f, 6.0f), new Vector3(5.4f, 0.7f, 6.0f), 285f, 64f),
                new Spotlight("Jewelry Spotlight", new Vector3(-6.0f, 6.35f, -5.0f), new Vector3(-6.0f, 0.7f, -5.0f), 250f, 56f),
                new Spotlight("Canopic Shrine Spotlight", new Vector3(0f, 6.35f, 9.5f), new Vector3(0f, 0.8f, 9.5f), 290f, 58f),
                new Spotlight("Ushabti Spotlight", new Vector3(-5.6f, 6.35f, 6.0f), new Vector3(-5.6f, 0.7f, 6.0f), 250f, 62f)
            };

            foreach (Spotlight data in spotData)
            {
                Transform fixture = CreateGroup(parent, data.Name + " Fixture");
                CreateCylinder("Recessed Spotlight Housing", fixture, data.Position + Vector3.up * 0.12f, new Vector3(0.24f, 0.10f, 0.24f), m.Charcoal, false);
                Light light = CreateLight(data.Name, fixture, LightType.Spot, data.Position, LookAt(data.Position, data.Target), new Color(1f, 0.72f, 0.47f), data.Intensity, 10.5f, data.Angle);
                light.innerSpotAngle = data.Angle * 0.60f;
                // The architectural key supplies the room shadowing. Keeping the
                // six exhibit spotlights shadow-free avoids overflowing URP's
                // punctual-light shadow atlas and is substantially faster in Play mode.
                light.shadows = LightShadows.None;
                light.shadowStrength = 0.58f;
                light.bounceIntensity = 0.8f;
            }

            foreach (Vector3 position in new[]
            {
                new Vector3(-8.3f, 2.1f, -8f), new Vector3(8.3f, 2.1f, -8f),
                new Vector3(-8.3f, 2.1f, 0f), new Vector3(8.3f, 2.1f, 0f),
                new Vector3(-8.3f, 2.1f, 8f), new Vector3(8.3f, 2.1f, 8f)
            })
            {
                Light accent = CreateLight("Warm Column Accent", parent, LightType.Point, position, Quaternion.identity, new Color(1f, 0.63f, 0.38f), 32f, 4.8f, 80f);
                accent.shadows = LightShadows.None;
            }

            // Neutral fills prevent the gallery from collapsing into black shadows.
            foreach (Vector3 position in new[] { new Vector3(0f, 4.2f, -7f), new Vector3(0f, 4.2f, 2f), new Vector3(0f, 4.2f, 9f) })
            {
                Light fill = CreateLight("Soft Neutral Ceiling Fill", parent, LightType.Point, position, Quaternion.identity, new Color(1f, 0.90f, 0.79f), 38f, 8.5f, 80f);
                fill.shadows = LightShadows.None;
            }
        }

        private readonly struct Spotlight
        {
            public Spotlight(string name, Vector3 position, Vector3 target, float intensity, float angle)
            {
                Name = name;
                Position = position;
                Target = target;
                Intensity = intensity;
                Angle = angle;
            }

            public string Name { get; }
            public Vector3 Position { get; }
            public Vector3 Target { get; }
            public float Intensity { get; }
            public float Angle { get; }
        }

        private static Light CreateLight(string name, Transform parent, LightType type, Vector3 position, Quaternion rotation, Color color, float intensity, float range, float spotAngle)
        {
            GameObject lightObject = new GameObject(name, typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.position = position;
            lightObject.transform.rotation = rotation;
            Light light = lightObject.GetComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.renderMode = LightRenderMode.Auto;
            return light;
        }

        private static void BuildPreviewCamera(Transform parent)
        {
            GameObject cameraObject = new GameObject("Gallery Preview Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = new Vector3(0f, 2.65f, -11.25f);
            cameraObject.transform.rotation = LookAt(cameraObject.transform.position, new Vector3(0f, 2.15f, 3.1f));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 61f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            camera.allowMSAA = true;
        }

        private static void ConfigureSceneLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.20f, 0.17f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.125f, 0.10f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.055f, 0.045f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.reflectionIntensity = 0.72f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.09f, 0.073f, 0.06f);
            RenderSettings.fogDensity = 0.0035f;
        }

        private static Quaternion LookAt(Vector3 from, Vector3 to)
        {
            return Quaternion.LookRotation(to - from, Vector3.up);
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static GameObject CreateCube(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool collider = true,
            Quaternion? rotation = null)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.rotation = rotation ?? Quaternion.identity;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            }
            return item;
        }

        private static GameObject CreateCylinder(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool collider = true)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
            }
            return item;
        }

        private static void EnsureFolder(string path)
        {
            string[] segments = path.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = $"{current}/{segments[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, segments[i]);
                }
                current = next;
            }
        }

        private static void EnsureSceneInBuildSettings()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
#endif
