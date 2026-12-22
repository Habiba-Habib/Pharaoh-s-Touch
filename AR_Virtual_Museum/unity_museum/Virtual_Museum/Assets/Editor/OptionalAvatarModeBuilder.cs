#if UNITY_EDITOR
using PharaohsTouch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PharaohsTouch.Editor
{
    public static class OptionalAvatarModeBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string RootName = "Stage 6 - Optional Avatar Mode";

        [InitializeOnLoadMethod]
        private static void BuildWhenMissing() => EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath &&
                GameObject.Find(RootName) == null)
                Build();
        };

        [MenuItem("Tools/Pharaoh's Touch/Build Optional Avatar Mode")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before building Avatar Mode.");
                return;
            }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            MuseumInteractionController interaction = Object.FindFirstObjectByType<MuseumInteractionController>();
            FirstPersonGalleryController originalMovement = Object.FindFirstObjectByType<FirstPersonGalleryController>();
            GestureMuseumBridge bridge = Object.FindFirstObjectByType<GestureMuseumBridge>();
            Camera originalCamera = Camera.main;
            if (interaction == null || originalMovement == null || bridge == null || originalCamera == null)
            {
                Debug.LogError("Avatar Mode needs the existing Stage 4 interaction and Stage 5 gesture systems. No protected system was changed.");
                return;
            }

            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            GameObject root = new GameObject(RootName);

            GameObject avatar = new GameObject("Visitor Avatar - Temporary Functional Humanoid");
            avatar.transform.SetParent(root.transform);
            // Leave enough space behind the visitor for the follow camera before
            // the entrance wall begins, while preserving the existing room layout.
            avatar.transform.SetPositionAndRotation(new Vector3(0f, 0.15f, -8.6f), Quaternion.identity);
            CharacterController character = avatar.AddComponent<CharacterController>();
            character.height = 1.82f;
            character.radius = 0.32f;
            character.center = new Vector3(0f, 0.91f, 0f);
            character.stepOffset = 0.24f;
            character.slopeLimit = 45f;

            TemporaryAvatarVisualAnimator visual = BuildTemporaryVisitorVisual(avatar.transform);
            AvatarGestureMotor motor = avatar.AddComponent<AvatarGestureMotor>();
            motor.Configure(interaction, visual);

            GameObject cameraObject = new GameObject("Avatar Third-Person Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData), typeof(ThirdPersonCameraRig));
            cameraObject.transform.SetParent(root.transform);
            Camera avatarCamera = cameraObject.GetComponent<Camera>();
            avatarCamera.nearClipPlane = 0.08f;
            avatarCamera.farClipPlane = 100f;
            avatarCamera.fieldOfView = 58f;
            ThirdPersonCameraRig rig = cameraObject.GetComponent<ThirdPersonCameraRig>();
            rig.Configure(avatar.transform, interaction);
            rig.SnapBehindTarget();

            AvatarModeManager manager = root.AddComponent<AvatarModeManager>();
            manager.Configure(originalCamera, originalMovement, avatar, avatarCamera, motor, rig, interaction, bridge);
            bridge.SetAvatarMode(manager);
            manager.SetAvatarMode(false);

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            Debug.Log("Optional Avatar Mode installed and saved DISABLED. Press F8 or use the on-screen button in Play mode to enable it.");
        }

        private static TemporaryAvatarVisualAnimator BuildTemporaryVisitorVisual(Transform avatar)
        {
            Material jacket = AvatarMaterial("Avatar Jacket", new Color(0.055f, 0.08f, 0.12f), .25f);
            Material trousers = AvatarMaterial("Avatar Trousers", new Color(0.075f, 0.075f, 0.085f), .18f);
            Material shirt = AvatarMaterial("Avatar Shirt", new Color(.72f, .69f, .61f), .3f);
            Material skin = AvatarMaterial("Avatar Skin", new Color(.56f, .34f, .23f), .28f);
            Material hair = AvatarMaterial("Avatar Hair", new Color(.035f, .025f, .02f), .12f);
            Material shoes = AvatarMaterial("Avatar Shoes", new Color(.025f, .022f, .02f), .4f);
            Material gold = AvatarMaterial("Avatar Badge", new Color(.62f, .43f, .15f), .65f, .25f);

            GameObject visualRoot = new GameObject("TEMPORARY HUMANOID VISUAL - REPLACE WITH LICENSED RIGGED AVATAR");
            visualRoot.transform.SetParent(avatar, false);

            Transform torso = Part(visualRoot.transform, "Tailored Jacket", PrimitiveType.Capsule, new Vector3(0f, 1.28f, 0f), new Vector3(0.34f, 0.39f, 0.22f), jacket).transform;
            Part(visualRoot.transform, "Shirt Front", PrimitiveType.Cube, new Vector3(0f, 1.39f, 0.215f), new Vector3(.14f, .2f, .018f), shirt);
            Part(visualRoot.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 1.59f, 0f), new Vector3(.095f, .09f, .095f), skin);
            Part(visualRoot.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.78f, 0.015f), new Vector3(0.205f, 0.255f, 0.205f), skin);
            Part(visualRoot.transform, "Hair", PrimitiveType.Sphere, new Vector3(0f, 1.9f, -0.018f), new Vector3(0.215f, 0.13f, 0.21f), hair);
            Part(visualRoot.transform, "Nose", PrimitiveType.Capsule, new Vector3(0f, 1.77f, .205f), new Vector3(.035f, .055f, .035f), skin).transform.localRotation = Quaternion.Euler(90f,0f,0f);
            Part(visualRoot.transform, "Left Eye", PrimitiveType.Sphere, new Vector3(-.073f, 1.83f, .195f), new Vector3(.018f,.012f,.009f), hair);
            Part(visualRoot.transform, "Right Eye", PrimitiveType.Sphere, new Vector3(.073f, 1.83f, .195f), new Vector3(.018f,.012f,.009f), hair);
            Part(visualRoot.transform, "Visitor Badge", PrimitiveType.Cube, new Vector3(0.18f, 1.39f, 0.225f), new Vector3(0.085f, 0.055f, 0.012f), gold);
            Part(visualRoot.transform, "Pelvis", PrimitiveType.Cube, new Vector3(0f, 0.94f, 0f), new Vector3(0.29f, 0.16f, 0.21f), trousers);

            Transform leftArm = Limb(visualRoot.transform, "Left Arm Pivot", new Vector3(-0.31f, 1.49f, 0f), new Vector3(0.095f, 0.38f, 0.095f), jacket);
            Transform rightArm = Limb(visualRoot.transform, "Right Arm Pivot", new Vector3(0.31f, 1.49f, 0f), new Vector3(0.095f, 0.38f, 0.095f), jacket);
            Part(leftArm, "Left Hand", PrimitiveType.Sphere, new Vector3(0f,-.79f,0f), new Vector3(.085f,.12f,.075f), skin);
            Part(rightArm, "Right Hand", PrimitiveType.Sphere, new Vector3(0f,-.79f,0f), new Vector3(.085f,.12f,.075f), skin);
            Transform leftLeg = Limb(visualRoot.transform, "Left Leg Pivot", new Vector3(-0.125f, 0.88f, 0f), new Vector3(0.125f, 0.47f, 0.145f), trousers);
            Transform rightLeg = Limb(visualRoot.transform, "Right Leg Pivot", new Vector3(0.125f, 0.88f, 0f), new Vector3(0.125f, 0.47f, 0.145f), trousers);
            Part(leftLeg, "Left Shoe", PrimitiveType.Cube, new Vector3(0f,-.97f,.075f), new Vector3(.13f,.09f,.24f), shoes);
            Part(rightLeg, "Right Shoe", PrimitiveType.Cube, new Vector3(0f,-.97f,.075f), new Vector3(.13f,.09f,.24f), shoes);

            TemporaryAvatarVisualAnimator animator = visualRoot.AddComponent<TemporaryAvatarVisualAnimator>();
            animator.Configure(leftArm, rightArm, leftLeg, rightLeg, torso);
            return animator;
        }

        private static Material AvatarMaterial(string name, Color color, float smoothness, float metallic = 0f)
        {
            const string folder = "Assets/Materials/Avatar";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Materials", "Avatar");
            string path = $"{folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Transform Limb(Transform parent, string name, Vector3 pivotPosition, Vector3 scale, Material material)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotPosition;
            GameObject mesh = Part(pivot.transform, name + " Mesh", PrimitiveType.Capsule, new Vector3(0f, -scale.y, 0f), scale, material);
            return pivot.transform;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType primitive, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
            return part;
        }
    }
}
#endif
