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
        public string[] objectiveSteps;
        public string[] objectiveKinds;
        public int requiredObjectives = 1;
        public int estimatedMinutes = 20;
        public string protagonistId;
        public string act;
    }

    [Serializable]
    public sealed class StorySave
    {
        public int missionIndex;
        public int objectiveProgress;
        public int checkpointIndex;
        public int checkpointMissionIndex;
        public int checkpointObjectiveProgress;
        public Vector3 checkpointPosition;
        public Vector3 checkpointRotation;
        public bool hasCheckpoint;
        public bool campaignComplete;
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
        private Image objectiveProgressFill;
        private bool missionFailed;
        private AndroidGameHUD androidHud;
        private string lastDialogueMissionId;

        public int CurrentMissionIndex => save != null ? save.missionIndex : 0;
        public int CurrentObjectiveProgress => save != null ? save.objectiveProgress : 0;
        public bool IsMissionFailed => missionFailed;
        public bool IsCampaignComplete => save != null && save.campaignComplete;
        public string CurrentMissionId => save == null || save.campaignComplete ? string.Empty : CurrentMission.id;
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
            androidHud = FindObjectOfType<AndroidGameHUD>();
            SetHudVisible(false);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void BuildCampaignIfMissing()
        {
            if (campaign == null || campaign.Length == 0)
                campaign = StoryCampaignContent.CreateCampaign();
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
            if(!save.hasCheckpoint)
            {
                save.checkpointPosition=new Vector3(0f,1.15f,-18f);
                save.checkpointRotation=Vector3.zero;
                save.checkpointIndex=-1;
                save.hasCheckpoint=true;
                SaveProgress();
            }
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
            groupObject.GetComponent<Image>().color = new Color(0.012f, 0.027f, 0.044f, 0.94f);
            panel = groupObject.GetComponent<CanvasGroup>();

            var accentObject = new GameObject("Mission card accent", typeof(RectTransform), typeof(Image));
            accentObject.transform.SetParent(groupObject.transform, false);
            var accentRect = accentObject.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(5f, 0f);
            accentObject.GetComponent<Image>().color = new Color(0.12f, 0.62f, 0.96f, 1f);

            chapterText = MakeLabel(groupObject.transform, "CHAPTER 01  /  STORY MODE", 21, new Vector2(18,-12), new Vector2(560,36), new Color(0.35f,0.78f,1f));
            briefingText = MakeLabel(groupObject.transform, "", 16, new Vector2(18,-50), new Vector2(610,58), Color.white);
            objectiveText = MakeLabel(groupObject.transform, "", 17, new Vector2(18,-108), new Vector2(610,34), new Color(1f,0.82f,0.48f));

            var trackObject = new GameObject("Mission progress track", typeof(RectTransform), typeof(Image));
            trackObject.transform.SetParent(groupObject.transform, false);
            var trackRect = trackObject.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0.04f, 0.08f);
            trackRect.anchorMax = new Vector2(0.96f, 0.08f);
            trackRect.sizeDelta = new Vector2(0f, 7f);
            trackObject.GetComponent<Image>().color = new Color(0.12f, 0.20f, 0.28f, 1f);

            var fillObject = new GameObject("Mission progress fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(trackObject.transform, false);
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            objectiveProgressFill = fillObject.GetComponent<Image>();
            objectiveProgressFill.color = new Color(0.16f, 0.66f, 1f, 1f);
            objectiveProgressFill.type = Image.Type.Filled;
            objectiveProgressFill.fillMethod = Image.FillMethod.Horizontal;
            objectiveProgressFill.fillAmount = 0f;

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
            if(NextCrime.Audio.NextCrimeAudioSystem.Instance!=null)NextCrime.Audio.NextCrimeAudioSystem.Instance.PlayStoryMusic();
            if(androidHud==null)androidHud=FindObjectOfType<AndroidGameHUD>();
            missionFailed = false;
            Time.timeScale = 1f;
            if (save.campaignComplete)
            {
                chapterText.text = "NEXTCRIME  /  STORY COMPLETE";
                briefingText.text = "The city remembers. Your choices shaped what came next.";
                objectiveText.text = "CAMPAIGN COMPLETE";
                if (androidHud != null) androidHud.SetMissionStatus("STORY MODE COMPLETE");
                return;
            }
            var mission = CurrentMission;
            var leadSwitcher=FindObjectOfType<StoryProtagonistSwitcher>();
            if(leadSwitcher!=null)leadSwitcher.SelectProtagonist(mission.protagonistId);
            chapterText.text = mission.act + "  /  CHAPTER " + (save.missionIndex + 1).ToString("00") + "  /  " + mission.title;
            briefingText.text = "[" + mission.protagonistId + "]  " + mission.briefing;
            RefreshObjective();
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (androidHud != null) androidHud.SetMissionStatus(mission.objective);
            MissionStarted?.Invoke(mission);
            if (StoryModeSession.Started && lastDialogueMissionId != mission.id)
                PlayCurrentMissionDialogue();
        }

        public void SetHudVisible(bool visible)
        {
            if(panel!=null){panel.alpha=visible?1f:0f;panel.blocksRaycasts=visible;}
        }

        public void StartStoryPresentation()
        {
            if(save==null||save.campaignComplete)return;
            var leadSwitcher=FindObjectOfType<StoryProtagonistSwitcher>();
            if(leadSwitcher!=null)leadSwitcher.SelectProtagonist(CurrentMission.protagonistId);
            lastDialogueMissionId=string.Empty;
            StartCurrentMission();
        }

        private void PlayCurrentMissionDialogue()
        {
            if(save==null||save.campaignComplete)return;
            var mission=CurrentMission;
            if(lastDialogueMissionId==mission.id)return;
            lastDialogueMissionId=mission.id;
            var dialogue=FindObjectOfType<StoryDialogueController>();
            if(dialogue==null)dialogue=new GameObject("NextCrime Dialogue Controller").AddComponent<StoryDialogueController>();
            dialogue.Play(StoryChapterDialogueCatalog.Get(save.missionIndex));
        }

        private void RefreshObjective()
        {
            if(androidHud==null)androidHud=FindObjectOfType<AndroidGameHUD>();
            if (objectiveText != null)
            {
                string currentStep = CurrentMission.objectiveSteps != null &&
                    save.objectiveProgress < CurrentMission.objectiveSteps.Length
                    ? CurrentMission.objectiveSteps[save.objectiveProgress]
                    : CurrentMission.objective;
                string currentKind = CurrentMission.objectiveKinds != null &&
                    save.objectiveProgress < CurrentMission.objectiveKinds.Length
                    ? CurrentMission.objectiveKinds[save.objectiveProgress]
                    : "REACH";
                string instruction = currentKind == "INTERACT" ? "  •  TAP INTERACT" :
                    currentKind == "ELIMINATE" ? "  •  ELIMINATE HOSTILES" :
                    currentKind == "DEFEND" ? "  •  HOLD POSITION" :
                    currentKind == "DRIVE" ? "  •  USE A VEHICLE" :
                    currentKind == "ESCAPE" ? "  •  ESCAPE IN A VEHICLE" : "";
                objectiveText.text = "OBJECTIVE  " + currentStep + instruction +
                    "  (" + save.objectiveProgress + "/" + CurrentMission.requiredObjectives + ")";
            }
            if (objectiveProgressFill != null)
                objectiveProgressFill.fillAmount = CurrentMission.requiredObjectives <= 0 ? 1f :
                    Mathf.Clamp01((float)save.objectiveProgress / CurrentMission.requiredObjectives);
            if (androidHud != null)
                androidHud.SetMissionStatus(CurrentMission.objective + "  " + save.objectiveProgress + "/" + CurrentMission.requiredObjectives);
        }

        public void AddObjectiveProgress(int amount = 1)
        {
            if (!StoryModeSession.Started || missionFailed || save.campaignComplete || amount <= 0) return;
            save.objectiveProgress = Mathf.Min(CurrentMission.requiredObjectives, save.objectiveProgress + amount);
            SaveProgress();
            RefreshObjective();
            ObjectiveProgressChanged?.Invoke(save.objectiveProgress);
            if (save.objectiveProgress >= CurrentMission.requiredObjectives) CompleteCurrentMission();
        }

        public void CompleteCurrentMission()
        {
            if (!StoryModeSession.Started || missionFailed || save.campaignComplete) return;
            var completed = CurrentMission;
            MissionCompleted?.Invoke(completed);
            save.objectiveProgress = 0;
            save.hasCheckpoint = false;
            if (save.missionIndex >= campaign.Length - 1)
            {
                save.campaignComplete = true;
                SaveProgress();
                if (briefingText != null) briefingText.text = "THE CITY REMEMBERS. CAMPAIGN COMPLETE."; 
                if (objectiveText != null) objectiveText.text = "STORY MODE COMPLETE";
                if (androidHud != null) androidHud.SetMissionStatus("STORY MODE COMPLETE");
                return;
            }
            save.missionIndex++;
            SaveProgress();
            StartCurrentMission();
        }

        public void SetCheckpoint(Transform checkpoint, int checkpointId)
        {
            if (checkpoint == null) return;
            if (save.checkpointIndex == checkpointId && save.hasCheckpoint) return;
            save.checkpointIndex = checkpointId;
            save.checkpointMissionIndex = save.missionIndex;
            save.checkpointObjectiveProgress = save.objectiveProgress;
            save.checkpointPosition = checkpoint.position + Vector3.up * 1.15f;
            save.checkpointRotation = checkpoint.eulerAngles;
            save.hasCheckpoint = true;
            SaveProgress();
        }

        public void FailCurrentMission(string reason)
        {
            if (!StoryModeSession.Started || missionFailed) return;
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
            var playerHealth=GameObject.FindGameObjectWithTag("Player");
            if(playerHealth!=null)
            {
                var health=playerHealth.GetComponent<NextCrime.Combat.SimpleHealth>();
                if(health!=null)health.ResetHealth();
            }
            if (save.hasCheckpoint)
            {
                save.missionIndex=Mathf.Clamp(save.checkpointMissionIndex,0,campaign.Length-1);
                save.objectiveProgress=Mathf.Clamp(save.checkpointObjectiveProgress,0,CurrentMission.requiredObjectives-1);
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    var controller = player.GetComponent<CharacterController>();
                    if (controller != null) controller.enabled = false;
                    player.transform.SetPositionAndRotation(save.checkpointPosition, Quaternion.Euler(save.checkpointRotation));
                    if (controller != null) controller.enabled = true;
                }
            }
            if(!save.hasCheckpoint)save.objectiveProgress=0;
            StoryObjectiveTrigger.ResetMission(CurrentMissionId);
            SaveProgress();
            StartCurrentMission();
            if (promptText != null) promptText.gameObject.SetActive(false);
        }

        public void ResetCampaign()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            save = new StorySave();
            lastDialogueMissionId=string.Empty;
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
            if(StoryModeSession.Started)StartCurrentMission();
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
        [SerializeField] private string requiredMissionId;
        [SerializeField] private string objectiveKind = "REACH";
        [SerializeField] private int requiredObjectiveIndex;
        [SerializeField] private float holdSeconds = 12f;
        private bool activated;
        private bool playerInside;
        private float holdTimer;
        private Renderer[] cachedRenderers;
        private Collider markerCollider;
        private bool lastVisible=true;
        public bool IsActiveObjective => !activated && markerCollider != null && markerCollider.enabled;
        public Vector3 WorldPosition => transform.position;
        private void Awake(){cachedRenderers=GetComponentsInChildren<Renderer>();markerCollider=GetComponent<Collider>();}
        public void Configure(string missionId,int objectiveIndex,int amount=1,string kind="REACH")
        {
            requiredMissionId=missionId;
            requiredObjectiveIndex=Mathf.Max(0,objectiveIndex);
            progressAmount=Mathf.Max(1,amount);
            objectiveKind=string.IsNullOrEmpty(kind)?"REACH":kind.ToUpperInvariant();
        }
        public static void ResetMission(string missionId)
        {
            foreach(var trigger in FindObjectsOfType<StoryObjectiveTrigger>(true))
                if(trigger.requiredMissionId==missionId){trigger.activated=false;trigger.holdTimer=0f;trigger.playerInside=false;}
            foreach(var target in FindObjectsOfType<StoryMissionTarget>(true))
                if(target.RequiredMissionId==missionId)target.ResetTarget();
        }
        private bool IsCurrentMission()
        {
            var director=StoryCampaignDirector.Instance;
            return StoryModeSession.Started && director!=null &&
                director.CurrentMissionId==requiredMissionId && director.CurrentObjectiveProgress==requiredObjectiveIndex && !activated;
        }
        private void Update()
        {
            bool current=IsCurrentMission();
            if(current!=lastVisible)
            {
                lastVisible=current;
                foreach(var renderer in cachedRenderers)renderer.enabled=current;
                if(markerCollider!=null)markerCollider.enabled=current;
            }
            if(!current)return;
            if(objectiveKind=="INTERACT"&&playerInside&&
                (Input.GetKeyDown(KeyCode.F)||AndroidMobileInput.ConsumeInteract()))
            {
                CompleteObjective();
                return;
            }
            if(objectiveKind=="DEFEND"&&playerInside)
            {
                holdTimer+=Time.deltaTime;
                if(holdTimer>=holdSeconds)CompleteObjective();
            }
        }
        private void OnTriggerEnter(Collider other)
        {
            if(!IsCurrentMission())return;
            if(other.CompareTag("Player"))
            {
                playerInside=true;
                if(objectiveKind=="REACH"||objectiveKind=="COLLECT")CompleteObjective();
                else if(objectiveKind=="DEFEND")holdTimer=0f;
            }
            if((objectiveKind=="DRIVE"||objectiveKind=="ESCAPE")&&VehicleRequirementMet(other))
                CompleteObjective();
        }
        private void OnTriggerStay(Collider other)
        {
            if(!IsCurrentMission())return;
            if(objectiveKind=="DEFEND"&&other.CompareTag("Player"))playerInside=true;
            if((objectiveKind=="DRIVE"||objectiveKind=="ESCAPE")&&VehicleRequirementMet(other))
                CompleteObjective();
        }
        private void OnTriggerExit(Collider other)
        {
            if(other.CompareTag("Player")){playerInside=false;if(objectiveKind=="DEFEND")holdTimer=0f;}
        }
        private bool VehicleRequirementMet(Collider other)
        {
            var vehicle=other.GetComponentInParent<NextCrime.Vehicles.VehicleEnterExitController>();
            if(vehicle==null||!vehicle.IsOccupied)return false;
            if(objectiveKind!="ESCAPE")return true;
            var body=vehicle.GetComponent<Rigidbody>();
            return body!=null&&body.velocity.magnitude>=8f;
        }

        public void CompleteObjective()
        {
            if(activated||!IsCurrentMission())return;
            activated=oneShot;
            var director=StoryCampaignDirector.Instance;
            if(director!=null)director.AddObjectiveProgress(progressAmount);
        }
    }

    /// <summary>Mission-scoped hostile target; defeating it advances the active objective.</summary>
    public sealed class StoryMissionTarget : MonoBehaviour
    {
        [SerializeField] private string requiredMissionId;
        [SerializeField] private int requiredObjectiveIndex;
        private Renderer[] renderers;
        private Collider[] colliders;
        private bool defeated;
        private bool visible;
        private bool advanceOnDefeat=true;
        public string RequiredMissionId=>requiredMissionId;
        public bool IsActiveTarget=>!defeated&&visible;
        public Vector3 WorldPosition=>transform.position;
        public void Configure(string missionId,int objectiveIndex,bool advance=true){requiredMissionId=missionId;requiredObjectiveIndex=Mathf.Max(0,objectiveIndex);advanceOnDefeat=advance;}
        private void Awake(){renderers=GetComponentsInChildren<Renderer>(true);colliders=GetComponentsInChildren<Collider>(true);}
        private void Update()
        {
            var director=StoryCampaignDirector.Instance;
            bool active=!defeated&&StoryModeSession.Started&&director!=null&&director.CurrentMissionId==requiredMissionId&&director.CurrentObjectiveProgress==requiredObjectiveIndex;
            if(active==visible)return;
            visible=active;
            foreach(var renderer in renderers)renderer.enabled=active;
            foreach(var collider in colliders)collider.enabled=active;
        }
        public void OnDefeated(GameObject source)
        {
            if(defeated)return;
            var director=StoryCampaignDirector.Instance;
            if(director==null||!StoryModeSession.Started||director.CurrentMissionId!=requiredMissionId||director.CurrentObjectiveProgress!=requiredObjectiveIndex)return;
            defeated=true;
            visible=false;
            foreach(var renderer in renderers)renderer.enabled=false;
            foreach(var collider in colliders)collider.enabled=false;
            if(advanceOnDefeat)director.AddObjectiveProgress();
        }
        public void ResetTarget(){defeated=false;visible=false;var health=GetComponent<NextCrime.Combat.SimpleHealth>();if(health!=null)health.ResetHealth();}
    }

    [DefaultExecutionOrder(-100)]
    public sealed class StoryCheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private int checkpointId;
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private string requiredMissionId;
        [SerializeField] private int requiredObjectiveIndex;
        private Collider checkpointCollider;
        private bool lastVisible=true;
        private void Awake(){checkpointCollider=GetComponent<Collider>();}
        public void Configure(int id,Transform point,string missionId="",int objectiveIndex=0){checkpointId=id;respawnPoint=point;requiredMissionId=missionId;requiredObjectiveIndex=Mathf.Max(0,objectiveIndex);}
        private void Update()
        {
            var director=StoryCampaignDirector.Instance;
            bool current=StoryModeSession.Started && director!=null && (string.IsNullOrEmpty(requiredMissionId)||director.CurrentMissionId==requiredMissionId) && director.CurrentObjectiveProgress==requiredObjectiveIndex;
            if(current==lastVisible)return;
            lastVisible=current;
            if(checkpointCollider!=null)checkpointCollider.enabled=current;
        }
        private void OnTriggerEnter(Collider other)
        {
            if (!StoryModeSession.Started || !other.CompareTag("Player")) return;
            if(!string.IsNullOrEmpty(requiredMissionId)&&StoryCampaignDirector.Instance!=null&&(StoryCampaignDirector.Instance.CurrentMissionId!=requiredMissionId||StoryCampaignDirector.Instance.CurrentObjectiveProgress!=requiredObjectiveIndex))return;
            var director = StoryCampaignDirector.Instance;
            if (director == null) return;
            director.SetCheckpoint(respawnPoint != null ? respawnPoint : transform, checkpointId);
        }
    }
}

namespace NextCrime.Story
{
    /// <summary>Mission-scoped hostile AI that pursues the player and applies close-range damage.</summary>
    [RequireComponent(typeof(UnityEngine.AI.NavMeshAgent))]
    public sealed class StoryMissionGuardAI : MonoBehaviour
    {
        [SerializeField] private float attackRange=1.65f;
        [SerializeField] private float attackDamage=8f;
        [SerializeField] private float attackCooldown=1.25f;
        private StoryMissionTarget missionTarget;
        private UnityEngine.AI.NavMeshAgent agent;
        private Transform player;
        private float nextAttack;
        private void Awake(){missionTarget=GetComponent<StoryMissionTarget>();agent=GetComponent<UnityEngine.AI.NavMeshAgent>();}
        private void Update()
        {
            if(missionTarget==null||!missionTarget.IsActiveTarget)
            {
                if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.ResetPath();
                return;
            }
            if(player==null)
            {
                var found=GameObject.FindGameObjectWithTag("Player");
                if(found!=null)player=found.transform;
            }
            if(player==null||agent==null||!agent.enabled||!agent.isOnNavMesh)return;
            float distance=Vector3.Distance(transform.position,player.position);
            if(distance>attackRange){agent.isStopped=false;agent.SetDestination(player.position);return;}
            agent.isStopped=true;
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation((player.position-transform.position).normalized),Time.deltaTime*8f);
            if(Time.time<nextAttack)return;
            nextAttack=Time.time+attackCooldown;
            var health=player.GetComponent<NextCrime.Combat.SimpleHealth>();
            if(health!=null)
            {
                health.TakeDamage(attackDamage,gameObject);
                if(health.Current<=0f&&StoryCampaignDirector.Instance!=null)
                    StoryCampaignDirector.Instance.FailCurrentMission("The crew was overwhelmed.");
            }
        }
    }
}
