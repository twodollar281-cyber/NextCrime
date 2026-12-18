using System;
using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>
    /// Android system TextToSpeech fallback for dialogue lines without recorded
    /// voice clips. Recorded voice assets always take priority.
    /// </summary>
    public sealed class NextCrimeDialogueSpeechService : MonoBehaviour
    {
        public static NextCrimeDialogueSpeechService Instance { get; private set; }
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject speech;
        private bool ready;
        private int utteranceIndex;
        private sealed class InitListener : AndroidJavaProxy
        {
            private readonly Action<int> callback;
            public InitListener(Action<int> onInit) : base("android.speech.tts.TextToSpeech$OnInitListener")
            {
                callback = onInit;
            }
            public void onInit(int status) { callback?.Invoke(status); }
        }
#endif
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    speech = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new InitListener(OnInitialized));
                }
            }
            catch (Exception error) { Debug.LogWarning("[NextCrime TTS] " + error.Message); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnInitialized(int status)
        {
            ready = status == 0;
            if (!ready) Debug.LogWarning("[NextCrime TTS] Android speech engine is unavailable.");
        }
#endif

        public void Speak(string text, bool playerLine = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!ready || speech == null) return;
            try
            {
                using (var locales = new AndroidJavaClass("java.util.Locale"))
                using (var locale = locales.CallStatic<AndroidJavaObject>("forLanguageTag", "en-US"))
                {
                    speech.Call<int>("setLanguage", locale);
                    speech.Call<int>("setSpeechRate", playerLine ? 1.02f : .96f);
                    speech.Call<int>("setPitch", playerLine ? .94f : 1.02f);
                    speech.Call<int>("speak", text, 0, null, "nextcrime_dialogue_" + (++utteranceIndex));
                }
            }
            catch (Exception error) { Debug.LogWarning("[NextCrime TTS] " + error.Message); }
#endif
        }

        public void Stop()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (speech != null)
            {
                try { speech.Call<int>("stop"); } catch { }
            }
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (speech != null)
            {
                try { speech.Call<int>("shutdown"); } catch { }
                speech.Dispose();
                speech = null;
            }
#endif
        }
    }

    public static class NextCrimeDialogueSpeechBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (NextCrimeDialogueSpeechService.Instance != null) return;
            new GameObject("NextCrime Dialogue Speech Service").AddComponent<NextCrimeDialogueSpeechService>();
        }
    }
}