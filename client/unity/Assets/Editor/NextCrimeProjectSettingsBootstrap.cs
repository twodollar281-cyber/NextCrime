using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NextCrime.Editor
{
    /// <summary>
    /// Reconstructs essential project configuration that must not be left to
    /// machine-specific Unity Editor defaults. Safe to run in Cloud Build.
    /// </summary>
    [InitializeOnLoad]
    public static class NextCrimeProjectSettingsBootstrap
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string UrpAssetPath = SettingsFolder + "/NextCrime_URP.asset";
        private static bool configuring;

        static NextCrimeProjectSettingsBootstrap()
        {
            EditorApplication.delayCall += EnsureConfigured;
        }

        public static void EnsureConfigured()
        {
            if (configuring || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            configuring = true;
            try
            {
                if (IsVulkanDiagnostic())
                {
                    ConfigureVulkanDiagnostic();
                    return;
                }

                if (IsBuiltInDiagnostic())
                {
                    ConfigureBuiltInDiagnostic();
                    return;
                }

                Directory.CreateDirectory(SettingsFolder);
                AssetDatabase.Refresh();

                var pipeline = FindPipelineAsset();
                if (pipeline == null)
                {
                    // Use Unity's own creation command so the renderer data and
                    // serialized defaults match the installed URP package version.
                    if (!EditorApplication.ExecuteMenuItem(
                        "Assets/Create/Rendering/URP Asset (with Universal Renderer)"))
                    {
                        throw new BuildFailedException(
                            "NEXTCRIME_URP_SETUP_FAILED: Unity could not create a URP Asset. " +
                            "Check that com.unity.render-pipelines.universal resolved successfully.");
                    }

                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    pipeline = FindPipelineAsset();
                }

                if (pipeline == null)
                    throw new BuildFailedException(
                        "NEXTCRIME_URP_SETUP_FAILED: no UniversalRenderPipelineAsset was created.");

                var currentPath = AssetDatabase.GetAssetPath(pipeline);
                if (currentPath != UrpAssetPath && !File.Exists(UrpAssetPath))
                {
                    var moveError = AssetDatabase.MoveAsset(currentPath, UrpAssetPath);
                    if (!string.IsNullOrEmpty(moveError))
                        Debug.LogWarning("[NC_CONFIG] Keeping generated URP asset at " +
                            currentPath + ": " + moveError);
                    else
                    {
                        AssetDatabase.Refresh();
                        pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
                    }
                }

                if (pipeline == null)
                    throw new BuildFailedException(
                        "NEXTCRIME_URP_SETUP_FAILED: generated URP asset could not be reloaded.");

                GraphicsSettings.defaultRenderPipeline = pipeline;

                // Explicitly assign the same pipeline to every quality tier. A
                // quality-level override can otherwise silently disable URP.
                int previousQuality = QualitySettings.GetQualityLevel();
                string[] qualityNames = QualitySettings.names;
                for (int i = 0; i < qualityNames.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                if (qualityNames.Length > 0)
                    QualitySettings.SetQualityLevel(
                        Mathf.Clamp(previousQuality, 0, qualityNames.Length - 1), false);

                // Conservative Android baseline: ARM64 IL2CPP with low managed
                // stripping reduces the risk of reflection/Resources types being
                // removed before startup. Raise stripping only after device tests.
                PlayerSettings.SetScriptingBackend(
                    BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetManagedStrippingLevel(
                    BuildTargetGroup.Android, ManagedStrippingLevel.Low);
                PlayerSettings.SetGraphicsAPIs(
                    BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

                AssetDatabase.SaveAssets();
                Debug.Log("[NC_CONFIG] READY unity=" + Application.unityVersion
                    + " urp=" + pipeline.name
                    + " urpPath=" + AssetDatabase.GetAssetPath(pipeline)
                    + " qualityLevels=" + qualityNames.Length
                    + " graphicsAPI=OpenGLES3"
                    + " backend=IL2CPP"
                    + " architecture=ARM64"
                    + " managedStripping=Low");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
            finally
            {
                configuring = false;
            }
        }

        private static bool IsVulkanDiagnostic()
        {
            var value = Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_VULKAN_DIAGNOSTIC");
            return value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static void ConfigureVulkanDiagnostic()
        {
            // Keep the Built-in pipeline used by PR #4, changing only the Android
            // graphics API so this is an A/B test against the GLES3 diagnostic.
            GraphicsSettings.defaultRenderPipeline = null;
            int previousQuality = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }
            if (qualityNames.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(previousQuality, 0, qualityNames.Length - 1), false);

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            AssetDatabase.SaveAssets();
            Debug.Log("[NC_VULKAN_DIAG] CONFIGURED pipeline=BuiltIn defaultPipeline=null " +
                "qualityOverrides=null graphicsAPI=Vulkan backend=IL2CPP architecture=ARM64");
        }

        private static bool IsBuiltInDiagnostic()
        {
            var value = Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC");
            return value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static void ConfigureBuiltInDiagnostic()
        {
            // Isolated test only: explicitly clear URP from the project and every
            // quality tier. The production/default path remains URP-enabled.
            GraphicsSettings.defaultRenderPipeline = null;
            int previousQuality = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }
            if (qualityNames.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(previousQuality, 0, qualityNames.Length - 1), false);

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Low);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            AssetDatabase.SaveAssets();
            Debug.Log("[NC_BUILTIN_DIAG] CONFIGURED pipeline=BuiltIn defaultPipeline=null qualityOverrides=null " +
                "graphicsAPI=OpenGLES3 backend=IL2CPP architecture=ARM64");
        }

        private static UniversalRenderPipelineAsset FindPipelineAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (existing != null) return existing;

            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset != null) return asset;
            }
            return null;
        }
    }
}
