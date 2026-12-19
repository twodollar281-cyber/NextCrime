using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NextCrime.Diagnostics
{
    /// <summary>
    /// On-device managed-error capture and a compact bottom-of-screen diagnostic panel.
    /// Native process termination (for example SIGTRAP) cannot be intercepted here.
    /// </summary>
    public sealed class NextCrimeLiveErrorPanel : MonoBehaviour
    {
        private const int MaxVisibleErrors = 4;
        private const string LogFileName = "nextcrime_diagnostics.log";

        private static readonly object QueueLock = new object();
        private static readonly object FileLock = new object();
        private static readonly Queue<string> PendingLines = new Queue<string>();
        private static readonly List<DiagnosticEntry> VisibleErrors = new List<DiagnosticEntry>();
        private static string logPath;
        private static bool installed;
        private static bool expanded;
        private static GUIStyle panelStyle;
        private static GUIStyle titleStyle;
        private static GUIStyle bodyStyle;
        private static Vector2 reportScroll;

        private sealed class DiagnosticEntry
        {
            public string Type;
            public string Message;
            public string Stack;
            public string Time;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (installed) return;
            installed = true;
            var host = new GameObject("NEXTCRIME | Live Error Diagnostics");
            DontDestroyOnLoad(host);
            host.AddComponent<NextCrimeLiveErrorPanel>();
        }

        private void Awake()
        {
            logPath = Path.Combine(Application.persistentDataPath, LogFileName);
            CapturePreviousAndroidCrashReport();
            Application.logMessageReceivedThreaded += OnUnityLog;
            SceneManager.sceneLoaded += OnSceneLoaded;

            Enqueue("============================================================");
            Enqueue("NEXTCRIME DIAGNOSTICS SESSION " + DateTime.UtcNow.ToString("O"));
            Enqueue("Unity=" + Application.unityVersion + " Platform=" + Application.platform);
            Enqueue("Device=" + SystemInfo.deviceModel + " OS=" + SystemInfo.operatingSystem);
            Enqueue("GPU=" + SystemInfo.graphicsDeviceName + " API=" + SystemInfo.graphicsDeviceType);
            Enqueue("LogPath=" + logPath);
            Enqueue("============================================================");
            Debug.Log("[NC_DIAG] Live diagnostics active. Log: " + logPath);
            ScanScene(SceneManager.GetActiveScene());
        }


        /// <summary>
        /// Native termination bypasses managed Unity callbacks. Query Android's
        /// OS-owned previous-process exit record at the next launch.
        /// </summary>
        private static void CapturePreviousAndroidCrashReport()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.nextcrime.diagnostics.CrashHistory"))
                {
                    string report = bridge.CallStatic<string>("consumePreviousCrashReport", activity);
                    if (string.IsNullOrEmpty(report)) return;

                    int rawProtoStart = report.IndexOf("RAW_TOMBSTONE_PROTOBUF_BASE64_BEGIN", StringComparison.Ordinal);
                    string panelReport = rawProtoStart >= 0
                        ? report.Substring(0, rawProtoStart) + "\n[Raw tombstone protobuf is preserved in nextcrime_diagnostics.log.]"
                        : report;
                    string previousSessionLog = ReadPreviousSessionLog();
                    if (!string.IsNullOrEmpty(previousSessionLog))
                        panelReport += "\n\n--- PREVIOUS UNITY SESSION LOG ---\n" + previousSessionLog;

                    AddVisibleError(
                        "PREVIOUS ANDROID PROCESS CRASH",
                        "Android recorded an abnormal exit during the previous run. Open FULL REPORT for the decoded OS trace and Unity logs.",
                        panelReport);
                    WriteImmediately("============================================================");
                    WriteImmediately("[PREVIOUS_PROCESS_CRASH_REPORT]");
                    WriteImmediately(report);
                    if (!string.IsNullOrEmpty(previousSessionLog))
                    {
                        WriteImmediately("[PREVIOUS_UNITY_SESSION_LOG]");
                        WriteImmediately(previousSessionLog);
                    }
                    WriteImmediately("============================================================");
                }
            }
            catch (Exception bridgeError)
            {
                WriteImmediately("[NC_DIAG_BRIDGE_ERROR] " + bridgeError);
            }
#endif
        }


        private static string ReadPreviousSessionLog()
        {
            try
            {
                if (!File.Exists(logPath)) return "";
                const int maxBytes = 512 * 1024;
                using (var stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long start = Math.Max(0, stream.Length - maxBytes);
                    stream.Seek(start, SeekOrigin.Begin);
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string content = reader.ReadToEnd();
                        int marker = content.LastIndexOf("NEXTCRIME DIAGNOSTICS SESSION", StringComparison.Ordinal);
                        return marker >= 0 ? content.Substring(marker) : content;
                    }
                }
            }
            catch
            {
                return "";
            }
        }

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnUnityLog;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Enqueue("[SCENE] Loaded name=" + scene.name + " path=" + scene.path + " mode=" + mode);
            ScanScene(scene);
        }

        private static void ScanScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            int missing = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform item in transforms)
                {
                    Component[] components = item.GetComponents<Component>();
                    for (int i = 0; i < components.Length; i++)
                    {
                        if (components[i] != null) continue;
                        missing++;
                        string message = "[MISSING_COMPONENT] Scene=" + scene.name
                            + " GameObject=" + GetHierarchyPath(item)
                            + " ComponentSlot=" + i
                            + " Detail=Serialized MonoBehaviour reference is missing.";
                        Enqueue(message);
                    }
                }
            }
            Enqueue("[SCENE_SCAN] Scene=" + scene.name + " MissingComponents=" + missing);
        }

        private static string GetHierarchyPath(Transform item)
        {
            var path = new StringBuilder(item.name);
            Transform parent = item.parent;
            while (parent != null)
            {
                path.Insert(0, parent.name + "/");
                parent = parent.parent;
            }
            return path.ToString();
        }

        private static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                if (type == LogType.Warning)
                    Enqueue("[WARNING] " + condition);
                return;
            }

            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string message = condition ?? "(empty Unity error message)";
            WriteImmediately("[" + type.ToString().ToUpperInvariant() + "] " + timestamp + " " + message);
            if (!string.IsNullOrEmpty(stackTrace)) WriteImmediately("[STACK] " + stackTrace);
        }

        private static void AddVisibleError(string type, string message, string stack)
        {
            lock (VisibleErrors)
            {
                VisibleErrors.Insert(0, new DiagnosticEntry
                {
                    Type = type,
                    Message = message,
                    Stack = stack ?? "",
                    Time = DateTime.Now.ToString("HH:mm:ss")
                });
                while (VisibleErrors.Count > MaxVisibleErrors)
                    VisibleErrors.RemoveAt(VisibleErrors.Count - 1);
            }
        }

        private static void Enqueue(string line)
        {
            lock (QueueLock) PendingLines.Enqueue(DateTime.UtcNow.ToString("O") + " " + line);
        }

        private static void WriteImmediately(string line)
        {
            if (string.IsNullOrEmpty(logPath)) return;
            try
            {
                lock (FileLock)
                {
                    using (var writer = new StreamWriter(logPath, true, Encoding.UTF8))
                    {
                        writer.WriteLine(DateTime.UtcNow.ToString("O") + " " + line);
                        writer.Flush();
                    }
                }
            }
            catch
            {
                // Never emit another Unity log from the logging failure path.
            }
        }

        private void Update()
        {
            FlushLog();
        }

        private void OnApplicationPause(bool paused)
        {
            Enqueue("[LIFECYCLE] ApplicationPause=" + paused);
            FlushLog();
        }

        private void OnApplicationQuit()
        {
            Enqueue("[LIFECYCLE] ApplicationQuit");
            FlushLog();
        }

        private static void FlushLog()
        {
            List<string> batch = new List<string>();
            lock (QueueLock)
            {
                while (PendingLines.Count > 0) batch.Add(PendingLines.Dequeue());
            }
            if (batch.Count == 0 || string.IsNullOrEmpty(logPath)) return;
            try
            {
                lock (FileLock)
                {
                    using (var writer = new StreamWriter(logPath, true, Encoding.UTF8))
                    {
                        foreach (string line in batch) writer.WriteLine(line);
                        writer.Flush();
                    }
                }
            }
            catch (Exception fileError)
            {
                Debug.LogWarning("[NC_DIAG] Could not write diagnostics log: " + fileError.Message);
            }
        }

        private void OnGUI()
        {
            if (VisibleErrors.Count == 0) return;

            float scale = Mathf.Clamp(Screen.width / 900f, .75f, 1.25f);
            float height = expanded ? Mathf.Min(Screen.height * .72f, 640f * scale) : 94f * scale;
            float margin = 12f * scale;
            Rect area = new Rect(margin, Screen.height - height - margin,
                Screen.width - margin * 2f, height);

            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(12, 12, 9, 8) };
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * scale), fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, .45f, .38f) } };
                bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(12 * scale), wordWrap = true, normal = { textColor = Color.white } };
            }

            GUI.Box(area, GUIContent.none, panelStyle);
            GUI.Label(new Rect(area.x + 10, area.y + 7, area.width - 20, 23 * scale),
                "NEXTCRIME  |  PREVIOUS CRASH REPORT", titleStyle);

            DiagnosticEntry latest;
            lock (VisibleErrors)
            {
                if (VisibleErrors.Count == 0) return;
                latest = VisibleErrors[0];
            }

            string text = latest.Time + "  " + latest.Type + "\n" + latest.Message;
            if (expanded && !string.IsNullOrEmpty(latest.Stack))
                text += "\n\nFULL CRASH REPORT / STACK TRACE\n" + latest.Stack;
            float buttonWidth = 105f * scale;
            Rect textArea = new Rect(area.x + 10, area.y + 32 * scale,
                area.width - 20, height - 72 * scale);
            if (expanded)
            {
                float contentWidth = textArea.width - 22f * scale;
                float contentHeight = Mathf.Max(textArea.height,
                    bodyStyle.CalcHeight(new GUIContent(text), contentWidth));
                reportScroll = GUI.BeginScrollView(textArea, reportScroll,
                    new Rect(0, 0, contentWidth, contentHeight));
                GUI.Label(new Rect(0, 0, contentWidth, contentHeight), text, bodyStyle);
                GUI.EndScrollView();
            }
            else
            {
                GUI.Label(textArea, text, bodyStyle);
            }

            if (GUI.Button(new Rect(area.xMax - buttonWidth - 8, area.yMax - 32 * scale, buttonWidth, 25 * scale),
                expanded ? "COLLAPSE" : "FULL REPORT"))
                expanded = !expanded;
        }
    }
}
