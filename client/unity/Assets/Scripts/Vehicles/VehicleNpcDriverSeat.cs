using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace NextCrime.Vehicles
{
    /// <summary>NPC driver occupant for ambient traffic cars; ejects occupant before player takes control.</summary>
    public sealed class VehicleNpcDriverSeat : MonoBehaviour
    {
        [SerializeField] private Transform npcRoot;
        [SerializeField] private Transform driverSeat;
        [SerializeField] private Transform ejectionPoint;
        [SerializeField] private Animator npcAnimator;
        [SerializeField] private string exitTrigger="ExitVehicle";
        [SerializeField] private float exitDuration=.55f;
        private NavMeshAgent agent;
        private AmbientTrafficDriver traffic;
        private bool occupied=true;

        private void Awake()
        {
            if(npcRoot!=null){agent=npcRoot.GetComponent<NavMeshAgent>();if(npcAnimator==null)npcAnimator=npcRoot.GetComponentInChildren<Animator>();}
            traffic=GetComponent<AmbientTrafficDriver>();
        }

        public bool IsNpcDriving=>occupied&&npcRoot!=null;

        public IEnumerator VacateForPlayer()
        {
            if(!IsNpcDriving)yield break;
            if(traffic!=null)traffic.enabled=false;
            if(agent!=null)agent.enabled=false;
            if(npcAnimator!=null&&!string.IsNullOrEmpty(exitTrigger))npcAnimator.SetTrigger(exitTrigger);
            Vector3 start=npcRoot.position;
            Quaternion startRotation=npcRoot.rotation;
            Vector3 end=ejectionPoint!=null?ejectionPoint.position:transform.position-transform.right*2.0f;
            Quaternion endRotation=ejectionPoint!=null?ejectionPoint.rotation:Quaternion.LookRotation(transform.forward,Vector3.up);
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
                if(agent.isOnNavMesh)agent.SetDestination(end+transform.forward*5f);
            }
            occupied=false;
        }
    }
}