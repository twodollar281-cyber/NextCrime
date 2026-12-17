using UnityEditor;

namespace NextCrime.Editor
{
    /// <summary>
    /// Applies consistent import settings to the Blender-generated city asset pack.
    /// Place generated FBX files under Assets/Art/Environment/Generated/.
    /// </summary>
    public sealed class NextCrimeCityAssetPostprocessor : AssetPostprocessor
    {
        private const string GeneratedCityFolder = "Assets/Art/Environment/Generated/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(GeneratedCityFolder))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.generateSecondaryUV = true;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
        }
    }
}
