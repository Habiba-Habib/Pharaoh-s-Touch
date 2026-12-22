#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PharaohsTouch.Editor
{
    public static class GeorgImportCheck
    {
        public static void Validate()
        {
            const string path = "Assets/Resources/Visitors/Georg/Georg.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var animator = model != null ? model.GetComponent<Animator>() : null;
            bool valid = animator != null && animator.avatar != null &&
                animator.avatar.isValid && animator.avatar.isHuman;
            Debug.Log("GEORG_IMPORT_VALID: " + valid);
            if (Application.isBatchMode) EditorApplication.Exit(valid ? 0 : 2);
        }
    }
}
#endif
