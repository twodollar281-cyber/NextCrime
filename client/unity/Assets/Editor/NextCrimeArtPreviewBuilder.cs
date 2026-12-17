using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Editor
{
    /// <summary>
    /// Builds a clean presentation scene around the generated city FBX.
    /// Run from the Unity menu: NextCrime > Art Pipeline > Build City Preview Scene.
    /// </summary>
    public static class NextCrimeArtPreviewBuilder
    {
        private const string ModelPath =
            "Assets/Art/Environment/Generated/nextcrime-city-assets.fbx";
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/NextCrime_ArtPreview.unity";

        [MenuItem("NextCrime/Art Pipeline/Build City Preview Scene")]
        public static void BuildPreviewScene()
        {
            var cityAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (cityAsset == null)
            {
                EditorUtility.DisplayDialog(
                    "NextCrime city asset not found",
                    "Copy nextcrime-city-assets.fbx from the GitHub Actions artifact into:\n\n" +
                    "Assets/Art/Environment/Generated/\n\n" +
                    "Then run this command again.",
                    "OK");
                return;
            }

            if (!Directory.Exists(SceneFolder))
                Directory.CreateDirectory(SceneFolder);

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.DefaultGameObjects,
                NewSceneMode.Single);

            var city = PrefabUtility.InstantiatePrefab(cityAsset, scene) as GameObject;
            if (city == null)
                city = Object.Instantiate(cityAsset);

            city.name = "NEXTCRIME | Generated City Asset Pack";
            city.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            city.transform.localScale = Vector3.one;

            var roots = scene.GetRootGameObjects();
            var cameraObject = System.Array.Find(
                roots, go => go.GetComponent<Camera>() != null);
            if (cameraObject == null)
            {
                cameraObject = new GameObject("Art Preview Camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            var previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.Skybox;
            previewCamera.fieldOfView = 48f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 1000f;
            cameraObject.transform.position = new Vector3(72f, 52f, -92f);
            cameraObject.transform.rotation = Quaternion.LookRotation(
                new Vector3(0f, 14f, 0f) - cameraObject.transform.position,
                Vector3.up);

            var directional = System.Array.Find(
                roots, go => go.GetComponent<Light>() != null);
            if (directional == null)
            {
                directional = new GameObject("NextCrime | Art Preview Sun");
                SceneManager.MoveGameObjectToScene(directional, scene);
            }

            var sun = directional.GetComponent<Light>();
            if (sun == null)
                sun = directional.AddComponent<Light>();

            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.91f, 0.78f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            directional.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.48f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.37f, 0.39f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.14f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.48f, 0.57f, 0.66f);
            RenderSettings.fogStartDistance = 125f;
            RenderSettings.fogEndDistance = 360f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "NextCrime preview scene created",
                "The generated city FBX has been placed in a new art-preview scene:\n\n" +
                ScenePath + "\n\n" +
                "Open the scene and press Play to inspect the asset pack.",
                "OK");
        }
    }
}
