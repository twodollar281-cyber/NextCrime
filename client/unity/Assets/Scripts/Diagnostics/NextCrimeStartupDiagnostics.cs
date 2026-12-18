using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace NextCrime.Diagnostics
{
    /// <summary>Captures early managed startup stages and device graphics information.</summary>
    public sealed class NextCrimeStartupDiagnostics : MonoBehaviour
    {
        private static bool installed;
        private float nextHeartbeat;
        private int heartbeatCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallBeforeSceneLoad()
        {
            if (installed) return;
            installed = true;
            Debug.Log("[NC_STARTUP] MANAGED_RUNTIME_BEFORE_SCENE_LOAD");
            Debug.Log("[NC_STARTUP] DEVICE model=" + SystemInfo.deviceModel
                + " os=" + SystemInfo.operatingSystem
                + " cpu=" + SystemInfo.processorType
                + " cores=" + SystemInfo.processorCount
                + " memoryMB=" + SystemInfo.systemMemorySize
                + " gpu=" + SystemInfo.graphicsDeviceName
                + " gpuVendor=" + SystemInfo.graphicsDeviceVendor
                + " graphicsApi=" + SystemInfo.graphicsDeviceType
                + " graphicsVersion=" + SystemInfo.graphicsDeviceVersion
                + " shaderLevel=" + SystemInfo.graphicsShaderLevel);
            Debug.Log("[NC_STARTUP] APP unity=" + Application.unityVersion
                + " platform=" + Application.platform
                + " dataPath=" + Application.dataPath
                + " persistentPath=" + Application.persistentDataPath);
            SceneManager.sceneLoaded += OnSceneLoaded;
            var host = new GameObject("NEXTCRIME | Startup Diagnostics");
            DontDestroyOnLoad(host);
            host.AddComponent<NextCrimeStartupDiagnostics>();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log("[NC_STARTUP] SCENE_LOADED name=" + scene.name
                + " path=" + scene.path + " mode=" + mode
                + " rootCount=" + scene.rootCount);
        }

        private void Awake()
        {
            Debug.Log("[NC_STARTUP] DIAGNOSTICS_AWAKE");
            Application.logMessageReceived += OnLogMessage;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLogMessage;
        }

        private void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                Debug.Log("[NC_STARTUP_CAPTURE] type=" + type + " message=" + condition
                    + (string.IsNullOrEmpty(stackTrace) ? "" : " stack=" + stackTrace));
        }

        private void Update()
        {
            if (Time.unscaledTime < nextHeartbeat) return;
            nextHeartbeat = Time.unscaledTime + 2f;
            heartbeatCount++;
            Debug.Log("[NC_STARTUP] HEARTBEAT n=" + heartbeatCount
                + " time=" + Time.realtimeSinceStartup.ToString("F1")
                + " fps=" + (1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)).ToString("F1")
                + " allocatedMB=" + (Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024))
                + " scene=" + SceneManager.GetActiveScene().name);
            if (heartbeatCount >= 10) enabled = false;
        }
    }
}