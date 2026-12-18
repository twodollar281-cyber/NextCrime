using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NextCrime.Editor
{
    /// <summary>Fail fast instead of shipping a player with an unconfigured render pipeline.</summary>
    public sealed class NextCrimeProjectSettingsBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -2000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            NextCrimeProjectSettingsBootstrap.EnsureConfigured();

            var diagnosticValue = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC");
            bool builtInDiagnostic = diagnosticValue == "1" ||
                string.Equals(diagnosticValue, "true", System.StringComparison.OrdinalIgnoreCase);
            var vulkanValue = System.Environment.GetEnvironmentVariable("NEXTCRIME_MINIMAL_VULKAN_DIAGNOSTIC");
            bool vulkanDiagnostic = vulkanValue == "1" ||
                string.Equals(vulkanValue, "true", System.StringComparison.OrdinalIgnoreCase);
            if (builtInDiagnostic || vulkanDiagnostic)
            {
                var diagnosticApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
                var expectedApi = vulkanDiagnostic ? GraphicsDeviceType.Vulkan : GraphicsDeviceType.OpenGLES3;
                if (GraphicsSettings.defaultRenderPipeline != null)
                    throw new BuildFailedException("NC_BUILTIN_DIAG_PIPELINE_NOT_NULL: default pipeline must be Built-in.");
                var diagnosticQualityNames = QualitySettings.names;
                int diagnosticPreviousQuality = QualitySettings.GetQualityLevel();
                for (int i = 0; i < diagnosticQualityNames.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    if (QualitySettings.renderPipeline != null)
                        throw new BuildFailedException("NC_BUILTIN_DIAG_QUALITY_OVERRIDE: quality tier '" +
                            diagnosticQualityNames[i] + "' still overrides the Built-in pipeline.");
                }
                if (diagnosticQualityNames.Length > 0)
                    QualitySettings.SetQualityLevel(Mathf.Clamp(diagnosticPreviousQuality, 0,
                        diagnosticQualityNames.Length - 1), false);
                if (diagnosticApis == null || diagnosticApis.Length != 1 || diagnosticApis[0] != expectedApi)
                    throw new BuildFailedException("NEXTCRIME_GRAPHICS_API_INVALID: diagnostic requires " + expectedApi + ".");
                Debug.Log("[NC_BUILTIN_DIAG_GUARD] PASS pipeline=BuiltIn qualityTiers=" +
                    diagnosticQualityNames.Length + " graphicsAPI=" + diagnosticApis[0]);
                return;
            }

            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
                throw new BuildFailedException(
                    "NEXTCRIME_URP_NOT_ACTIVE: Android build stopped because the default render pipeline is not URP.");

            var qualityNames = QualitySettings.names;
            int previousQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (!(QualitySettings.renderPipeline is UniversalRenderPipelineAsset))
                    throw new BuildFailedException(
                        "NEXTCRIME_URP_QUALITY_MISSING: quality tier '" + qualityNames[i] +
                        "' does not use a URP asset.");
            }
            if (qualityNames.Length > 0)
                QualitySettings.SetQualityLevel(
                    Mathf.Clamp(previousQuality, 0, qualityNames.Length - 1), false);

            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            if (apis == null || apis.Length == 0 || apis[0] != GraphicsDeviceType.OpenGLES3)
                throw new BuildFailedException(
                    "NEXTCRIME_GRAPHICS_API_INVALID: Android graphics API must be explicitly configured.");

            Debug.Log("[NC_CONFIG_GUARD] PASS platform=Android pipeline=URP qualityTiers=" +
                qualityNames.Length + " graphicsAPI=" + apis[0]);
        }
    }
}
