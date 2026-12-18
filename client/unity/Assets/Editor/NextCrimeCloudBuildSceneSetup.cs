using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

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

            var minimalDiagnostic = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_DIAGNOSTIC");
            var builtInDiagnostic = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC");
            var vulkanDiagnostic = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_VULKAN_DIAGNOSTIC");
            if (minimalDiagnostic == "1" ||
                string.Equals(minimalDiagnostic, "true", System.StringComparison.OrdinalIgnoreCase) ||
                builtInDiagnostic == "1" ||
                string.Equals(builtInDiagnostic, "true", System.StringComparison.OrdinalIgnoreCase) ||
                vulkanDiagnostic == "1" ||
                string.Equals(vulkanDiagnostic, "true", System.StringComparison.OrdinalIgnoreCase))
            {
                NextCrimeStoryBuild.PrepareMinimalDiagnosticSceneForCloudBuild();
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

    /// <summary>Builds the authored city/NPC/traffic scene automatically when generated FBX assets are present.</summary>
    public sealed class NextCrimeStoryScenePreprocessor : IPreprocessBuildWithReport
    {
        private const string CityPath="Assets/Art/Environment/Generated/nextcrime-city-assets.fbx";
        private const string VehicleFolder="Assets/Art/Vehicles/Generated";
        private static readonly string[] RequiredVehicles =
        {
            "police_suv.fbx",
            "luxury_sports_coupe.fbx",
            "performance_sedan.fbx",
            "urban_suv.fbx",
            "police_interceptor_sedan.fbx",
            "hypercar.fbx",
            "police_motorcycle_i.fbx",
            "street_sport_bike.fbx"
        };

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            // Keep the established GLES3 baseline for production and the Built-in
            // GLES3 diagnostic. The Vulkan diagnostic must preserve Vulkan so the test
            // changes only the graphics API, not the render pipeline or scene.
            var vulkanDiagnostic = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_VULKAN_DIAGNOSTIC");
            bool vulkanOnly = vulkanDiagnostic == "1" ||
                string.Equals(vulkanDiagnostic, "true", System.StringComparison.OrdinalIgnoreCase);
            if (!vulkanOnly)
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            Debug.Log("[NEXTCRIME_ANDROID_GRAPHICS] Explicit graphics API: " +
                string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)));

            // The isolated minimal-player test intentionally bypasses all Story scene
            // generation and its required Blender assets. Keep normal Story builds unchanged.
            if (NextCrimeStoryBuild.MinimalDiagnosticBuildActive)
            {
                Debug.Log("[NC_MINIMAL_DIAG] Story scene preprocessor bypassed.");
                return;
            }

            // Never allow a successful-looking Android build from the placeholder scene.
            // The complete Story scene requires the Blender-generated city and vehicle FBX files.
            var city = AssetDatabase.LoadAssetAtPath<GameObject>(CityPath);
            if (city == null)
            {
                throw new BuildFailedException(
                    "NEXTCRIME_STORY_ASSETS_MISSING: " + CityPath +
                    " was not generated. Use the repository's GitHub Actions workflow " +
                    "'Build NextCrime Story Mode Android APK', which runs Blender before Unity.");
            }

            foreach (var vehicle in RequiredVehicles)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(VehicleFolder + "/" + vehicle);
                if (asset == null)
                {
                    throw new BuildFailedException(
                        "NEXTCRIME_STORY_ASSET_MISSING: " + VehicleFolder + "/" + vehicle +
                        ". Run the Blender vehicle-generation step before building.");
                }
            }

            if (!NextCrimeStoryBuild.ScenePreparedForCurrentEditorSession)
            {
                Debug.Log("NEXTCRIME_ANDROID_PREBUILD: generating authored city, NavMesh, contacts, pedestrians and traffic.");
                NextCrimeStoryBuild.BuildStoryScene();
            }
        }
    }
}