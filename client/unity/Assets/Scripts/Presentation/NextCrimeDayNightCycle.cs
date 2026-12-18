using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Presentation
{
    /// <summary>Slow, seamless city day/night lighting cycle. Duration is configurable in real-time minutes.</summary>
    public sealed class NextCrimeDayNightCycle : MonoBehaviour
    {
        [SerializeField, Min(2f)] private float fullCycleMinutes = 24f;
        [SerializeField, Range(0f, 1f)] private float startingTime = 0.32f;
        [SerializeField] private bool runAutomatically = true;
        private Light sun;
        private Light[] streetLights;
        private float clock;
        private float refreshTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindObjectOfType<NextCrimeDayNightCycle>() != null) return;
            var go = new GameObject("NextCrime | Day Night Cycle");
            DontDestroyOnLoad(go);
            go.AddComponent<NextCrimeDayNightCycle>();
        }

        private void Awake()
        {
            clock = startingTime;
            sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (var light in FindObjectsOfType<Light>())
                    if (light.type == LightType.Directional) { sun = light; break; }
            }
            RefreshLightingSources();
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyLighting();
        }

        private void Update()
        {
            if (runAutomatically)
            {
                clock = Mathf.Repeat(clock + Time.deltaTime / (fullCycleMinutes * 60f), 1f);
                refreshTimer += Time.deltaTime;
                if (refreshTimer >= 0.25f) { refreshTimer = 0f; ApplyLighting(); }
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshLightingSources();
            ApplyLighting();
        }

        private void RefreshLightingSources()
        {
            if (sun == null)
            {
                sun = RenderSettings.sun;
                if (sun == null)
                    foreach (var light in FindObjectsOfType<Light>())
                        if (light.type == LightType.Directional) { sun = light; break; }
            }
            RefreshStreetLights();
        }

        private void RefreshStreetLights()
        {
            var all = FindObjectsOfType<Light>(true);
            streetLights = System.Array.FindAll(all, light =>
                light.type == LightType.Point || light.type == LightType.Spot
                    ? light.name.ToLowerInvariant().Contains("streetlight") ||
                      light.name.ToLowerInvariant().Contains("luminaire")
                    : false);
        }

        private void ApplyLighting()
        {
            float angle = clock * 360f - 90f;
            float daylight = Mathf.Clamp01((Mathf.Sin(clock * Mathf.PI * 2f - Mathf.PI * 0.5f) + 0.12f) / 0.72f);
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(angle, 28f, 0f);
                sun.intensity = Mathf.Lerp(0.025f, 1.2f, daylight);
                sun.color = Color.Lerp(new Color(0.34f, 0.43f, 0.72f), new Color(1f, 0.88f, 0.70f), daylight);
                sun.shadows = daylight > 0.12f ? LightShadows.Soft : LightShadows.None;
            }

            RenderSettings.ambientIntensity = Mathf.Lerp(0.55f, 1.12f, daylight);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.65f, 1.0f, daylight);
            RenderSettings.ambientSkyColor = Color.Lerp(
                new Color(0.018f, 0.028f, 0.075f), new Color(0.36f, 0.49f, 0.68f), daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(
                new Color(0.035f, 0.04f, 0.09f), new Color(0.43f, 0.44f, 0.45f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(
                new Color(0.012f, 0.016f, 0.035f), new Color(0.13f, 0.14f, 0.16f), daylight);
            RenderSettings.fogColor = Color.Lerp(
                new Color(0.025f, 0.035f, 0.09f), new Color(0.52f, 0.61f, 0.70f), daylight);
            RenderSettings.fogStartDistance = Mathf.Lerp(65f, 145f, daylight);
            RenderSettings.fogEndDistance = Mathf.Lerp(260f, 620f, daylight);

            bool night = daylight < 0.24f;
            if (streetLights != null)
                foreach (var lamp in streetLights)
                    if (lamp != null) lamp.enabled = night;

        }

        public void SetTimeNormalized(float normalizedTime)
        {
            clock = Mathf.Repeat(normalizedTime, 1f);
            ApplyLighting();
        }
    }
}