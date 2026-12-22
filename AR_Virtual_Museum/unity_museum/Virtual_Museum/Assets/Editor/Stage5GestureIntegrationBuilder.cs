#if UNITY_EDITOR
using PharaohsTouch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PharaohsTouch.Editor
{
    public static class Stage5GestureIntegrationBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string ObjectName = "Stage 5 - Python Gesture TCP Integration";
        [InitializeOnLoadMethod]
        private static void BuildWhenNeeded() => EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath && GameObject.Find(ObjectName) == null) Build();
        };

        [MenuItem("Tools/Pharaoh's Touch/Build Stage 5 Gesture Integration")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Exit Play mode first."); return; }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            MuseumInteractionController controller = Object.FindFirstObjectByType<MuseumInteractionController>();
            if (controller == null) { Debug.LogError("Build Stage 4 interaction first."); return; }
            GameObject old = GameObject.Find(ObjectName); if (old != null) Object.DestroyImmediate(old);
            GameObject root = new GameObject(ObjectName);
            GestureTcpServer server = root.AddComponent<GestureTcpServer>();
            GestureMuseumBridge bridge = root.AddComponent<GestureMuseumBridge>(); bridge.Configure(server, controller);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            Debug.Log("Stage 5 localhost TCP gesture integration installed on port 5055.");
        }
    }
}
#endif
