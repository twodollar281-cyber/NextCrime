using System;
using UnityEngine;

namespace NextCrime.Story
{
    [Serializable]
    public sealed class StorySideMission
    {
        public string id;
        public string title;
        [TextArea] public string briefing;
        public string objective;
        public int rewardCash;
        public bool repeatable;
        public string contactId;
    }

    /// <summary>Persistent optional jobs from recurring contacts, separate from the main campaign.</summary>
    public sealed class StorySideMissionDirector : MonoBehaviour
    {
        public static StorySideMissionDirector Instance { get; private set; }
        private const string SavePrefix="NextCrime.Story.SideMission.";
        private StorySideMission active;
        public StorySideMission ActiveMission=>active;
        public event Action<StorySideMission> SideMissionStarted;
        public event Action<StorySideMission> SideMissionCompleted;

        private void Awake()
        {
            if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);
        }
        public bool CanStart(StorySideMission mission)
        {
            if(mission==null||active!=null)return false;
            return mission.repeatable||PlayerPrefs.GetInt(SavePrefix+mission.id,0)==0;
        }
        public bool StartMission(StorySideMission mission)
        {
            if(!CanStart(mission))return false;
            active=mission;
            PlayerPrefs.SetString(SavePrefix+"ACTIVE",mission.id);PlayerPrefs.Save();
            var hud=FindObjectOfType<AndroidGameHUD>();
            if(hud!=null)hud.SetMissionStatus("SIDE JOB / "+mission.title+" — "+mission.objective);
            SideMissionStarted?.Invoke(mission);return true;
        }
        public void CompleteObjective()
        {
            if(active==null)return;
            var completed=active;
            if(!completed.repeatable)PlayerPrefs.SetInt(SavePrefix+completed.id,1);
            PlayerPrefs.SetInt("NextCrime.Player.Cash",PlayerPrefs.GetInt("NextCrime.Player.Cash",0)+Mathf.Max(0,completed.rewardCash));
            PlayerPrefs.DeleteKey(SavePrefix+"ACTIVE");PlayerPrefs.Save();active=null;
            var hud=FindObjectOfType<AndroidGameHUD>();
            if(hud!=null&&StoryCampaignDirector.Instance!=null)hud.SetMissionStatus(StoryCampaignDirector.Instance.CurrentMissionId);
            SideMissionCompleted?.Invoke(completed);
        }
        public void RestoreMission(StorySideMission mission)
        {
            if(mission==null||active!=null)return;
            if(PlayerPrefs.GetString(SavePrefix+"ACTIVE",string.Empty)!=mission.id)return;
            if(!mission.repeatable&&PlayerPrefs.GetInt(SavePrefix+mission.id,0)!=0){PlayerPrefs.DeleteKey(SavePrefix+"ACTIVE");return;}
            active=mission;
            var hud=FindObjectOfType<AndroidGameHUD>();
            if(hud!=null)hud.SetMissionStatus("SIDE JOB / "+mission.title+" — "+mission.objective);
        }
        public void AbandonMission(){active=null;PlayerPrefs.DeleteKey(SavePrefix+"ACTIVE");PlayerPrefs.Save();}
    }

    public sealed class StorySideMissionContact : MonoBehaviour
    {
        [SerializeField] private StorySideMission mission;
        [SerializeField] private float range=2.8f;
        [SerializeField] private KeyCode interactKey=KeyCode.F;
        private Transform player;
        public void Configure(StorySideMission value){mission=value;}
        private void Update()
        {
            if(player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)player=p.transform;}
            if(player==null||Vector3.Distance(player.position,transform.position)>range)return;
            if(Input.GetKeyDown(interactKey)||AndroidMobileInput.ConsumeInteract())
                if(InstanceExists())StorySideMissionDirector.Instance.StartMission(mission);
        }
        private bool InstanceExists(){return StorySideMissionDirector.Instance!=null;}
    }

    public sealed class StorySideMissionObjective : MonoBehaviour
    {
        [SerializeField] private string missionId;
        [SerializeField] private bool oneShot=false;
        private bool done;
        private Renderer[] cachedRenderers;
        private Collider objectiveCollider;
        private bool lastVisible=true;
        private void Awake(){cachedRenderers=GetComponentsInChildren<Renderer>();objectiveCollider=GetComponent<Collider>();}
        public void Configure(string id){missionId=id;}
        private void Update()
        {
            var director=StorySideMissionDirector.Instance;
            bool current=director!=null&&director.ActiveMission!=null&&director.ActiveMission.id==missionId&&!done;
            if(current==lastVisible)return;
            lastVisible=current;
            foreach(var renderer in cachedRenderers)renderer.enabled=current;
            if(objectiveCollider!=null)objectiveCollider.enabled=current;
        }
        private void OnTriggerEnter(Collider other)
        {
            if(done||!other.CompareTag("Player"))return;
            var director=StorySideMissionDirector.Instance;
            if(director==null||director.ActiveMission==null||director.ActiveMission.id!=missionId)return;
            done=oneShot;director.CompleteObjective();
        }
    }

    public static class StorySideMissionBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(StorySideMissionDirector.Instance!=null)return;
            new GameObject("NextCrime Side Mission Director").AddComponent<StorySideMissionDirector>();
        }
    }
}