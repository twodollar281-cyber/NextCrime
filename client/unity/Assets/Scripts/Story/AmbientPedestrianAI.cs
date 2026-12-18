using UnityEngine;
using UnityEngine.AI;

namespace NextCrime.Story
{
    /// <summary>Ambient pedestrian brain: wander between NavMesh points, pause, look around and react.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AmbientPedestrianAI : MonoBehaviour
    {
        [SerializeField] private Transform[] route;
        [SerializeField] private float waitMin=1.5f,waitMax=5.5f;
        [SerializeField] private float arrivalDistance=1.2f;
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParameter="Speed";
        private NavMeshAgent agent;
        private int routeIndex;
        private float waitUntil;
        private Transform player;
        private bool reacting;
        private bool waiting;

        private void Awake(){agent=GetComponent<NavMeshAgent>();if(animator==null)animator=GetComponentInChildren<Animator>();}
        private void Start(){ChooseNextPoint();}
        private void Update()
        {
            if(player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)player=p.transform;}
            if(player!=null&&Vector3.Distance(player.position,transform.position)<3.0f&&!reacting)
            {reacting=true;agent.isStopped=true;transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(player.position-transform.position),Time.deltaTime*3f);}
            else if(reacting&&player!=null&&Vector3.Distance(player.position,transform.position)>4.5f){reacting=false;agent.isStopped=false;ChooseNextPoint();}
            if(!reacting&&!agent.pathPending&&agent.remainingDistance<=arrivalDistance&&!waiting)
            {
                waiting=true;
                agent.isStopped=true;
                waitUntil=Time.time+Random.Range(waitMin,waitMax);
            }
            if(waiting&&Time.time>=waitUntil)
            {
                waiting=false;
                ChooseNextPoint();
            }
            if(animator!=null)animator.SetFloat(speedParameter,agent.velocity.magnitude);
        }
        private void ChooseNextPoint()
        {
            if(route==null||route.Length==0)return;
            routeIndex=(routeIndex+Random.Range(1,route.Length))%route.Length;
            if(route[routeIndex]==null)return;
            if(agent.isOnNavMesh){waiting=false;agent.isStopped=false;agent.SetDestination(route[routeIndex].position);}
        }
        public void ReactToThreat(Vector3 threatPosition)
        {
            if(agent==null||!agent.isOnNavMesh)return;
            Vector3 away=(transform.position-threatPosition).normalized;
            agent.isStopped=false;agent.SetDestination(transform.position+away*Random.Range(8f,16f));
        }
    }
}