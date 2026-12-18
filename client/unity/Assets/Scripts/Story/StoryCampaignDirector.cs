using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NextCrime.Story
{
    [Serializable]
    public sealed class StoryMission
    {
        public string id;
        public string title;
        [TextArea] public string briefing;
        public string objective;
        public int requiredObjectives = 1;
    }

    [Serializable]
    public sealed class StorySave
    {
        public int missionIndex;
        public int objectiveProgress;
        public int checkpointIndex;
        public Vector3 checkpointPosition;
        public Vector3 checkpointRotation;
        public bool hasCheckpoint;
    }

    /// <summary>
    /// Story campaign runtime: persistent mission progress, objective tracking,
    /// checkpoint respawn and retry. Mission content is supplied by the campaign.
    /// </summary>
    public sealed class StoryCampaignDirector : MonoBehaviour
    {
        public static StoryCampaignDirector Instance { get; private set; }
        private const string SaveKey = "NextCrime.Story.Save.v1";
        [SerializeField] private StoryMission[] campaign;
        private StorySave save;
        private Text chapterText, briefingText, objectiveText, promptText;
        private CanvasGroup panel;
        private bool missionFailed;

        public int CurrentMissionIndex => save != null ? save.missionIndex : 0;
        public bool IsMissionFailed => missionFailed;
        public event Action<StoryMission> MissionStarted;
        public event Action<int> ObjectiveProgressChanged;
        public event Action<StoryMission> MissionCompleted;
        public event Action MissionFailed;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildCampaignIfMissing();
            LoadProgress();
            BuildHud();
            StartCurrentMission();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void BuildCampaignIfMissing()
        {
            if (campaign != null && campaign.Length > 0) return;
            campaign = new[]
            {
                new StoryMission { id="S01", title="COLD STREETS", briefing="The city never sleeps. Tonight, one small job will pull you into a much bigger war.", objective="Reach the meeting point", requiredObjectives=1 },
                new StoryMission { id="S02", title="NO TURNING BACK", briefing="A deal goes wrong. Get out, keep your head down, and find the person who set you up.", objective="Escape the district", requiredObjectives=2 },
                new StoryMission { id="S03", title="OLD DEBTS", briefing="An old contact has information, but nothing in this city comes free.", objective="Complete the contact's tasks", requiredObjectives=3 }
            };
        }

        private void LoadProgress()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { save = JsonUtility.FromJson<StorySave>(PlayerPrefs.GetString(SaveKey)); }
                catch { save = null; }
            }
            if (save == null) save = new StorySave();
            save.missionIndex = Mathf.Clamp(save.missionIndex, 0, campaign.Length - 1);
            save.objectiveProgress = Mathf.Clamp(save.objectiveProgress, 0, CurrentMission.requiredObjectives);
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private StoryMission CurrentMission => campaign[Mathf.Clamp(save.missionIndex, 0, campaign.Length - 1)];

        private void BuildHud()
        {
            var root = new GameObject("NextCrime Story HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var groupObject = new GameObject("Mission card", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            groupObject.transform.SetParent(root.transform, false);
            var rect = groupObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.035f, 0.84f);
            rect.anchorMax = new Vector2(0.39f, 0.985f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            groupObject.GetComponent<Image>().color = new Color(0.018f, 0.035f, 0.055f, 0.88f);
            panel = groupObject.GetComponent<CanvasGroup>();
            chapterText = MakeLabel(groupObject.transform, "CHAPTER 01  /  STORY MODE", 22, new Vector2(18,-12), new Vector2(520,36), new Color(0.35f,0.78f,1f));
            briefingText = MakeLabel(groupObject.transform, "", 17, new Vector2(18,-51), new Vector2(610,58), Color.white);
            objectiveText = MakeLabel(groupObject.transform, "", 18, new Vector2(18,-112), new Vector2(600,38), new Color(1f,0.78f,0.34f));
            promptText = MakeLabel(root.transform, "", 24, Vector2.zero, new Vector2(760,120), Color.white);
            var promptRect = promptText.rectTransform;
            promptRect.anchorMin = promptRect.anchorMax = new Vector2(.5f,.5f);
            promptRect.anchoredPosition = Vector2.zero;
            promptText.alignment = TextAnchor.MiddleCenter;
            promptText.gameObject.SetActive(false);
        }

        private Text MakeLabel(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, Color color)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0,1);
            rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private void StartCurrentMission()
        {
            missionFailed = false;
            var mission = CurrentMission;
            chapterText.text = "CHAPTER " + (save.missionIndex + 1).ToString("00") + "  /  " + mission.title;
            briefingText.text = mission.briefing;
            RefreshObjective();
            if (promptText != null) promptText.gameObject.SetActive(false);
            MissionStarted?.Invoke(mission);
        }

        private void RefreshObjective()
        {
            if (objectiveText != null)
                objectiveText.text = "OBJECTIVE  " + CurrentMission.objective + "  (" + save.objectiveProgress + "/" + CurrentMission.requiredObjectives + ")";
        }

        public void AddObjectiveProgress(int amount = 1)
        {
            if (missionFailed || amount <= 0) return;
            save.objectiveProgress = Mathf.Min(CurrentMission.requiredObjectives, save.objectiveProgress + amount);
            SaveProgress();
            RefreshObjective();
            ObjectiveProgressChanged?.Invoke(save.objectiveProgress);
            if (save.objectiveProgress >= CurrentMission.requiredObjectives) CompleteCurrentMission();
        }

        public void CompleteCurrentMission()
        {
            if (missionFailed) return;
            var completed = CurrentMission;
            MissionCompleted?.Invoke(completed);
            save.missionIndex = Mathf.Min(save.missionIndex + 1, campaign.Length - 1);
            save.objectiveProgress = 0;
            save.hasCheckpoint = false;
            SaveProgress();
            StartCurrentMission();
        }

        public void SetCheckpoint(Transform checkpoint, int checkpointId)
        {
            if (checkpoint == null) return;
            save.checkpointIndex = checkpointId;
            save.checkpointPosition = checkpoint.position;
            save.checkpointRotation = checkpoint.eulerAngles;
            save.hasCheckpoint = true;
            SaveProgress();
        }

        public void FailCurrentMission(string reason)
        {
            if (missionFailed) return;
            missionFailed = true;
            MissionFailed?.Invoke();
            if (promptText != null)
            {
                promptText.text = "MISSION FAILED\n" + reason + "\nTap RETRY in the pause menu or press R";
                promptText.gameObject.SetActive(true);
            }
            Time.timeScale = 0f;
        }

        public void RetryFromCheckpoint()
        {
            Time.timeScale = 1f;
            missionFailed = false;
            if (save.hasCheckpoint)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    var controller = player.GetComponent<CharacterController>();
                    if (controller != null) controller.enabled = false;
                    player.transform.SetPositionAndRotation(save.checkpointPosition, Quaternion.Euler(save.checkpointRotation));
                    if (controller != null) controller.enabled = true;
                }
            }
            save.objectiveProgress = 0;
            SaveProgress();
            StartCurrentMission();
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        public void ResetCampaign()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            save = new StorySave();
            SaveProgress();
            StartCurrentMission();
        }

        private void Update()
        {
            if (missionFailed && Input.GetKeyDown(KeyCode.R)) RetryFromCheckpoint();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            if (chapterText == null) BuildHud();
            StartCurrentMission();
        }
    }

    public static class StoryModeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (StoryCampaignDirector.Instance != null) return;
            var go = new GameObject("NextCrime Story Campaign Director");
            go.AddComponent<StoryCampaignDirector>();
        }
    }

    public sealed class StoryObjectiveTrigger : MonoBehaviour
    {
        [SerializeField] private int progressAmount = 1;
        [SerializeField] private bool oneShot = true;
        private bool activated;
        private void OnTriggerEnter(Collider other)
        {
            if (activated || !other.CompareTag("Player")) return;
            var director = StoryCampaignDirector.Instance;
            if (director == null) return;
            activated = oneShot;
            director.AddObjectiveProgress(progressAmount);
        }
    }

    public sealed class StoryCheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private int checkpointId;
        [SerializeField] private Transform respawnPoint;
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var director = StoryCampaignDirector.Instance;
            if (director == null) return;
            director.SetCheckpoint(respawnPoint != null ? respawnPoint : transform, checkpointId);
        }
    }
}