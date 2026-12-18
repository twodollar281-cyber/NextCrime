using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NextCrime.Presentation
{
    /// <summary>Adaptive cinematic rendering and urban atmosphere for Android.</summary>
    public sealed class NextCrimeVisualQualityDirector : MonoBehaviour
    {
        private static NextCrimeVisualQualityDirector instance;
        private int requestedPreset = -1;
        private string activePreset = "AUTO";
        public string CurrentPresetLabel => activePreset;
        [SerializeField] private float highRenderScale = 1.0f;
        [SerializeField] private float balancedRenderScale = 0.88f;
        [SerializeField] private float performanceRenderScale = 0.72f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("NextCrime Visual Quality Director");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<NextCrimeVisualQualityDirector>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            requestedPreset = PlayerPrefs.GetInt("NextCrime.Graphics.Preset", -1);
            ApplyAdaptiveQuality();
            ApplyCityAtmosphere();
            BuildPostProcessing();
            ConfigureCameras();
            SceneManager.sceneLoaded += OnSceneLoaded;
            OptimizeStaticCity(SceneManager.GetActiveScene());
        }

        private void ApplyAdaptiveQuality()
        {
            int ram = SystemInfo.systemMemorySize;
            int gpuMemory = SystemInfo.graphicsMemorySize;
            int shader = SystemInfo.graphicsShaderLevel;
            bool gpuMemoryUnknown = gpuMemory <= 0;
            bool supportsHigh = ram >= 6000 && (gpuMemoryUnknown || gpuMemory >= 2048) && shader >= 45;
            bool supportsBalanced = ram >= 3500 && (gpuMemoryUnknown || gpuMemory >= 1024) && shader >= 35;
            bool high = requestedPreset == 2 ? supportsHigh : requestedPreset < 0 && supportsHigh;
            bool balanced = requestedPreset == 1 ? supportsBalanced :
                requestedPreset == 2 ? !high && supportsBalanced :
                requestedPreset < 0 && !high && supportsBalanced;
            if (requestedPreset == 0) { high = false; balanced = false; }
            activePreset = high ? "HIGH" : balanced ? "BALANCED" : "PERFORMANCE";

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = high ? 60 : (balanced ? 45 : 30);
            QualitySettings.antiAliasing = high ? 4 : (balanced ? 2 : 0);
            QualitySettings.shadows = high ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.HardOnly;
            QualitySettings.shadowResolution = high ? UnityEngine.ShadowResolution.VeryHigh : (balanced ? UnityEngine.ShadowResolution.High : UnityEngine.ShadowResolution.Medium);
            QualitySettings.shadowDistance = high ? 105f : (balanced ? 62f : 28f);
            QualitySettings.shadowCascades = high ? 4 : (balanced ? 2 : 1);
            QualitySettings.lodBias = high ? 1.6f : (balanced ? 1.15f : 0.8f);
            QualitySettings.maximumLODLevel = high ? 0 : 1;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = high ? 768 : (balanced ? 512 : 256);
            QualitySettings.particleRaycastBudget = high ? 256 : 64;

            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                pipeline.renderScale = high ? highRenderScale : (balanced ? balancedRenderScale : performanceRenderScale);
                pipeline.shadowDistance = QualitySettings.shadowDistance;
                pipeline.msaaSampleCount = high ? 4 : (balanced ? 2 : 1);
            }
            Debug.Log("[NextCrime] Graphics preset: " + activePreset +
                " | GPU: " + SystemInfo.graphicsDeviceName + " | RAM: " + ram + " MB");
        }

        public void CycleQualityPreset()
        {
            requestedPreset = requestedPreset < 0 ? 0 : requestedPreset >= 2 ? -1 : requestedPreset + 1;
            PlayerPrefs.SetInt("NextCrime.Graphics.Preset", requestedPreset);
            PlayerPrefs.Save();
            ApplyAdaptiveQuality();
            ConfigureCameras();
        }

        private static void ApplyCityAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.reflectionIntensity = 1.0f;
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_AtmosphereThickness", 1.15f);
                sky.SetColor("_SkyTint", new Color(0.72f, 0.80f, 0.92f));
                sky.SetColor("_GroundColor", new Color(0.30f, 0.29f, 0.27f));
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                DynamicGI.UpdateEnvironment();
            }
            RenderSettings.ambientIntensity = 1.12f;
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.47f, 0.65f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.43f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.13f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.48f, 0.57f, 0.66f);
            RenderSettings.fogStartDistance = 145f;
            RenderSettings.fogEndDistance = 620f;

            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (var candidate in FindObjectsOfType<Light>())
                    if (candidate.type == LightType.Directional) { sun = candidate; break; }
            }
            if (sun == null)
            {
                var sunObject = new GameObject("NextCrime | City Sun");
                sun = sunObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            }
            sun.color = new Color(1f, 0.88f, 0.72f);
            sun.intensity = 1.28f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowBias = 0.045f;
            sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = sun;
        }

        private void BuildPostProcessing()
        {
            var root = new GameObject("NextCrime | Global Cinematic Volume");
            root.transform.SetParent(transform, false);
            var volume = root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = volume.profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.30f);
            bloom.scatter.Override(0.68f);

            var color = volume.profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.12f);
            color.contrast.Override(15f);
            color.saturation.Override(14f);

            var tone = volume.profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var vignette = volume.profile.Add<Vignette>(true);
            vignette.intensity.Override(0.11f);
            vignette.smoothness.Override(0.78f);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            OptimizeStaticCity(scene);
            ConfigureCameras();
        }

        private static void OptimizeStaticCity(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.name.Contains("Generated City") && !root.name.Contains("nextcrime-city-assets") && !root.name.Contains("Open World City")) continue;
                foreach (var item in root.GetComponentsInChildren<Transform>(true)) item.gameObject.isStatic = true;
                StaticBatchingUtility.Combine(root);
                Debug.Log("[NextCrime] Static city batching prepared: " + root.name);
            }
        }

        private static void ConfigureCameras()
        {
            foreach (var camera in FindObjectsOfType<Camera>())
            {
                camera.allowHDR = true;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 850f);
                camera.usePhysicalProperties = false;
                var data = camera.GetComponent<UniversalAdditionalCameraData>();
                if(data==null)data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
        }
    }
}