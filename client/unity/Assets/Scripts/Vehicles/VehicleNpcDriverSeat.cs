using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using NextCrime.Story;

namespace NextCrime.Vehicles
{
    /// <summary>NPC driver occupant for ambient traffic cars; vacates the driver seat before player entry.</summary>
    public sealed class VehicleNpcDriverSeat : MonoBehaviour
    {
        [SerializeField] private Transform npcRoot;
        [SerializeField] private Transform driverSeat;
        [SerializeField] private Transform ejectionPoint;
        [SerializeField] private Animator npcAnimator;
        [SerializeField] private string exitTrigger="ExitVehicle";
        [SerializeField] private float exitDuration=.55f;
        private NavMeshAgent agent;
        private CapsuleCollider npcCollider;
        private ProceduralPedestrianAnimation gait;
        [SerializeField] private Vector3 seatedLocalOffset=new Vector3(0f,-.35f,0f);
        private AmbientTrafficDriver traffic;
        private bool occupied=true;

        private void Awake()
        {
            if(npcRoot!=null)
            {
                agent=npcRoot.GetComponent<NavMeshAgent>();
                npcCollider=npcRoot.GetComponent<CapsuleCollider>();
                gait=npcRoot.GetComponent<ProceduralPedestrianAnimation>();
                if(npcAnimator==null)npcAnimator=npcRoot.GetComponentInChildren<Animator>();
                if(agent!=null&&agent.enabled)agent.enabled=false;
                if(npcCollider!=null)npcCollider.enabled=false;
                if(gait!=null)gait.enabled=false;
                if(driverSeat!=null){npcRoot.SetParent(driverSeat,false);npcRoot.localPosition=seatedLocalOffset;npcRoot.localRotation=Quaternion.identity;}
            }
            traffic=GetComponent<AmbientTrafficDriver>();
        }

        public void Configure(Transform npc,Transform seat,Transform exit,Animator animator=null)
        {
            npcRoot=npc;driverSeat=seat;ejectionPoint=exit;
            if(animator!=null)npcAnimator=animator;
            if(npcRoot!=null)
            {
                agent=npcRoot.GetComponent<NavMeshAgent>();
                npcCollider=npcRoot.GetComponent<CapsuleCollider>();
                gait=npcRoot.GetComponent<ProceduralPedestrianAnimation>();
                if(agent!=null&&agent.enabled)agent.enabled=false;
                if(npcCollider!=null)npcCollider.enabled=false;
                if(gait!=null)gait.enabled=false;
                if(driverSeat!=null){npcRoot.SetParent(driverSeat,false);npcRoot.localPosition=seatedLocalOffset;npcRoot.localRotation=Quaternion.identity;}
            }
        }
        public bool IsNpcDriving=>occupied&&npcRoot!=null;

        public IEnumerator VacateForPlayer()
        {
            if(!IsNpcDriving)yield break;
            if(traffic!=null)traffic.enabled=false;
            Vector3 start=npcRoot.position;
            Quaternion startRotation=npcRoot.rotation;
            npcRoot.SetParent(null,true);
            if(agent!=null&&agent.enabled)agent.enabled=false;
            if(npcCollider!=null)npcCollider.enabled=true;
            if(gait!=null)gait.enabled=true;
            if(npcAnimator!=null&&!string.IsNullOrEmpty(exitTrigger))npcAnimator.SetTrigger(exitTrigger);
            Vector3 end=ejectionPoint!=null?ejectionPoint.position:transform.position-transform.forward*2f;
            if(agent!=null&&NavMesh.SamplePosition(end,out NavMeshHit exitHit,4f,NavMesh.AllAreas))end=exitHit.position;
            Quaternion endRotation=ejectionPoint!=null?ejectionPoint.rotation:Quaternion.LookRotation(transform.right,Vector3.up);
            float elapsed=0;
            while(elapsed<exitDuration)
            {
                elapsed+=Time.deltaTime;
                float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/exitDuration));
                npcRoot.position=Vector3.Lerp(start,end,t);
                npcRoot.rotation=Quaternion.Slerp(startRotation,endRotation,t);
                yield return null;
            }
            npcRoot.SetPositionAndRotation(end,endRotation);
            if(agent!=null)
            {
                agent.enabled=true;
                Vector3 destination=end+transform.right*5f;
                if(NavMesh.SamplePosition(destination,out NavMeshHit destinationHit,5f,NavMesh.AllAreas))destination=destinationHit.position;
                if(agent.isOnNavMesh)agent.SetDestination(destination);
            }
            occupied=false;
        }
    }
}