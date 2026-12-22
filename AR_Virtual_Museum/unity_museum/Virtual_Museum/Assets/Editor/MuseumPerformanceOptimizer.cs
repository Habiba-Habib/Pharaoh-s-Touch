using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PharaohsTouch.Editor
{
    /// <summary>Applies conservative Play-mode lighting optimizations to the gallery.</summary>
    [InitializeOnLoad]
    public static class MuseumPerformanceOptimizer
    {
        private const string SessionKey = "PharaohsTouch.PerformanceOptimizationV1";

        static MuseumPerformanceOptimizer()
        {
            EditorApplication.delayCall += ApplyOnce;
        }

        [MenuItem("Tools/Pharaoh's Touch/Optimize Gallery Performance")]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "TutankhamunGallery")
            {
                Debug.LogWarning("Open TutankhamunGallery before applying performance settings.");
                return;
            }

            int changed = 0;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type != LightType.Spot || light.shadows == LightShadows.None) continue;
                Undo.RecordObject(light, "Optimize museum spotlight");
                light.shadows = LightShadows.None;
                EditorUtility.SetDirty(light);
                changed++;
            }

            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"Gallery performance optimization applied: {changed} spotlight shadow caster(s) disabled; ambient and directional lighting preserved.");
        }

        private static void ApplyOnce()
        {
            if (SessionState.GetBool(SessionKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().name != "TutankhamunGallery") return;
            SessionState.SetBool(SessionKey, true);
            Apply();
        }
    }
}
