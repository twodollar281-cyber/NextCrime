using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Editor
{
    /// <summary>
    /// Ensures Unity Cloud Build always has a valid enabled scene.
    /// Full authored Story scene remains preferred when present.
    /// </summary>
    [InitializeOnLoad]
    public static class NextCrimeCloudBuildSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/NextCrime_Story.unity";

        static NextCrimeCloudBuildSceneSetup()
        {
            EditorApplication.delayCall += EnsureBuildScene;
        }

        private static void EnsureBuildScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureBuildScene;
                return;
            }

            Directory.CreateDirectory("Assets/Scenes");
            var existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (existing == null)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var cameraObject = new GameObject("NEXTCRIME | Main Camera");
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 65f;
                camera.nearClipPlane = 0.08f;
                camera.farClipPlane = 650f;
                cameraObject.AddComponent<AudioListener>();
                cameraObject.transform.position = new Vector3(0f, 8f, -14f);
                cameraObject.transform.rotation = Quaternion.Euler(18f, 0f, 0f);

                var sunObject = new GameObject("NEXTCRIME | Directional Sun");
                var sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.Soft;
                sunObject.transform.rotation = Quaternion.Euler(42f, -30f, 0f);

                var world = new GameObject("NEXTCRIME | World Bootstrap");
                world.AddComponent<global::NextCrime.NextCrimeWorldBootstrap>();

                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("NEXTCRIME_CLOUD_SCENE_CREATED: " + ScenePath);
            }

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(x => x.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("NEXTCRIME_BUILD_SCENE_CONFIGURED: " + ScenePath);
        }
    }
}