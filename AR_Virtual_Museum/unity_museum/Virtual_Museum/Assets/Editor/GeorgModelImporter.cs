#if UNITY_EDITOR
using UnityEditor;

namespace PharaohsTouch.Editor
{
    public sealed class GeorgModelImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Resources/Visitors/Georg/";

        private void OnPreprocessModel()
        {
            if (assetPath != Folder + "Georg.fbx") return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(Folder) && assetPath.Contains("_Normal"))
                ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
        }
    }
}
#endif
