using UnityEngine;
using NextCrime.Audio;
using NextCrime.Story;
using NextCrime.Vehicles;

namespace NextCrime.World
{
    /// <summary>Story-only heat system. Crimes raise a five-level wanted rating; players lose pursuit by creating distance.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class NextCrimeWantedDirector : MonoBehaviour
    {
        public static NextCrimeWantedDirector Instance { get; private set; }
        private static readonly float[] Thresholds = { 0f, 1.15f, 2.8f, 4.9f, 7.8f, 11.5f };
        private float heat;
        private Vector3 lastCrimePosition;
        private float lastCrimeAt = -1000f;
        private float lastPoliceSightAt = -1000f;
        private float nextHudRefresh;
        private int wantedLevel;
        public int WantedLevel => wantedLevel;
        public Vector3 LastCrimePosition => lastCrimePosition;

        private void Awake()
        {
            if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}
            Instance=this;
            DontDestroyOnLoad(gameObject);
        }

        public void ReportCrime(float severity,Vector3 position)
        {
            if(!StoryModeSession.Started||severity<=0f)return;
            heat=Mathf.Clamp(heat+severity,0f,16f);
            lastCrimePosition=position;
            lastCrimeAt=Time.time;
            RefreshWantedLevel();
        }

        public void NotifyPoliceSight(float distance)
        {
            if(distance<=78f)lastPoliceSightAt=Time.time;
        }

        private void Update()
        {
            if(!StoryModeSession.Started)
            {
                if(wantedLevel!=0||heat>0f)
                {
                    heat=0f;
                    wantedLevel=0;
                    ApplyHud();
                }
                return;
            }
            if(heat>0f&&Time.time-lastCrimeAt>18f&&Time.time-lastPoliceSightAt>9f)
            {
                heat=Mathf.MoveTowards(heat,0f,Time.deltaTime*.11f);
                RefreshWantedLevel();
            }
            if(Time.unscaledTime>=nextHudRefresh)
            {
                nextHudRefresh=Time.unscaledTime+1f;
                ApplyHud();
            }
        }

        private void RefreshWantedLevel()
        {
            int next=0;
            for(int i=1;i<Thresholds.Length;i++)
                if(heat>=Thresholds[i])next=i;
            if(next==wantedLevel)return;
            wantedLevel=next;
            ApplyHud();
            Debug.Log("[NextCrime Wanted] Level "+wantedLevel);
        }

        private void ApplyHud()
        {
            var hud=FindObjectOfType<AndroidGameHUD>();
            if(hud!=null)hud.SetWantedLevel(wantedLevel);
        }

        private void OnDestroy(){if(Instance==this)Instance=null;}
    }

    /// <summary>Police traffic cars switch from waypoint patrol to pursuit when a story crime is reported.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class NextCrimePolicePursuitAI : MonoBehaviour
    {
        [SerializeField] private float acceleration=17f;
        [SerializeField] private float maxSpeed=31f;
        [SerializeField] private float turnRate=3.2f;
        private Rigidbody body;
        private AmbientTrafficDriver traffic;
        private VehicleEnterExitController seat;
        private AudioSource siren;
        private Transform player;
        private bool pursuing;
        private bool playerOccupiedPoliceVehicle;
        private float nextSightCheck;

        private void Awake()
        {
            body=GetComponent<Rigidbody>();
            traffic=GetComponent<AmbientTrafficDriver>();
            seat=GetComponent<VehicleEnterExitController>();
            NextCrimeAudioSystem.Ensure();
            var manager=NextCrimeAudioSystem.Instance;
            siren=gameObject.AddComponent<AudioSource>();
            siren.clip=manager!=null?manager.PoliceSirenClip:null;
            siren.loop=true;
            siren.playOnAwake=false;
            siren.spatialBlend=1f;
            siren.minDistance=8f;
            siren.maxDistance=120f;
            if(siren.clip!=null)siren.Play();
            siren.volume=0f;
        }

        private void FixedUpdate()
        {
            var wanted=NextCrimeWantedDirector.Instance;
            bool shouldPursue=StoryModeSession.Started&&wanted!=null&&wanted.WantedLevel>0;
            if(seat!=null&&seat.IsOccupied)
            {
                playerOccupiedPoliceVehicle=true;
                pursuing=false;
                if(traffic!=null)traffic.enabled=false;
                if(siren!=null)siren.volume=0f;
                return;
            }
            if(!shouldPursue)
            {
                if(pursuing||playerOccupiedPoliceVehicle)
                {
                    pursuing=false;
                    playerOccupiedPoliceVehicle=false;
                    if(traffic!=null)traffic.enabled=true;
                }
                if(siren!=null)siren.volume=0f;
                return;
            }
            if(!pursuing)
            {
                pursuing=true;
                playerOccupiedPoliceVehicle=false;
                if(traffic!=null)traffic.enabled=false;
            }
            if(player==null)
            {
                var found=GameObject.FindGameObjectWithTag("Player");
                if(found!=null)player=found.transform;
            }
            if(player==null||body==null)return;
            Vector3 delta=player.position-transform.position;
            delta.y=0f;
            float distance=delta.magnitude;
            if(Time.time>=nextSightCheck)
            {
                nextSightCheck=Time.time+.5f;
                wanted.NotifyPoliceSight(distance);
            }
            int level=wanted.WantedLevel;
            if(siren!=null)siren.volume=Mathf.Clamp01(.10f+level*.075f)*NextCrimeAudioSystem.Instance.EffectsGain;
            if(distance<9f)
            {
                body.velocity=Vector3.Lerp(body.velocity,Vector3.zero,Time.fixedDeltaTime*1.5f);
                return;
            }
            Vector3 direction=delta.normalized;
            Quaternion target=Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Euler(0f,-90f,0f);
            body.MoveRotation(Quaternion.Slerp(body.rotation,target,turnRate*Time.fixedDeltaTime));
            float speed=Vector3.Dot(body.velocity,transform.right);
            if(speed<maxSpeed/3.6f)
                body.AddForce(transform.right*(acceleration+level*2.2f),ForceMode.Acceleration);
            if(body.velocity.magnitude>maxSpeed/3.6f)
                body.velocity=body.velocity.normalized*(maxSpeed/3.6f);
        }
    }

    public static class NextCrimeWantedBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(NextCrimeWantedDirector.Instance!=null)return;
            new GameObject("NextCrime Wanted Director").AddComponent<NextCrimeWantedDirector>();
        }
    }
}
