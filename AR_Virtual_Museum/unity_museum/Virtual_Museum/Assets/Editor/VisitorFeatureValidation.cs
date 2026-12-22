#if UNITY_EDITOR
using System;
using PharaohsTouch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PharaohsTouch.Editor
{
    public static class VisitorFeatureValidation
    {
        [MenuItem("Tools/Pharaoh's Touch/Validate Visitor Features")]
        public static void Run()
        {
            const string scenePath = "Assets/Scenes/TutankhamunGallery.unity";
            if (SceneManager.GetActiveScene().path != scenePath)
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            if (UnityEngine.Object.FindFirstObjectByType<MuseumInteractionController>() == null ||
                UnityEngine.Object.FindFirstObjectByType<GestureMuseumBridge>() == null ||
                UnityEngine.Object.FindFirstObjectByType<MuseumInfoPanel>() == null)
                throw new InvalidOperationException("A required museum interaction component is missing.");

            Exhibit[] exhibits = UnityEngine.Object.FindObjectsByType<Exhibit>(FindObjectsSortMode.None);
            if (exhibits.Length == 0) throw new InvalidOperationException("No exhibits were found.");
            int specificGuides = 0;
            foreach (Exhibit exhibit in exhibits)
            {
                if (string.IsNullOrWhiteSpace(exhibit.ArtifactName) ||
                    string.IsNullOrWhiteSpace(exhibit.HistoricalPeriod) ||
                    string.IsNullOrWhiteSpace(exhibit.Description) ||
                    string.IsNullOrWhiteSpace(exhibit.Significance))
                    throw new InvalidOperationException("An exhibit has incomplete visitor information.");
                string key = MuseumVisitorMenu.GuideKey(exhibit);
                AudioClip clip = Resources.Load<AudioClip>("AudioGuides/" + key);
                if (clip == null || clip.length < 1f)
                    throw new InvalidOperationException("An exhibit audio guide is missing or empty.");
                if (key != "MuseumContext") specificGuides++;
            }
            Debug.Log($"Visitor feature validation passed for {exhibits.Length} exhibits. " +
                $"{specificGuides} use individual recordings and {exhibits.Length - specificGuides} use the gallery overview.");
        }
    }
}
#endif
