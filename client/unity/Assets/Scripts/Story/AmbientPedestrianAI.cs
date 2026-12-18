using UnityEngine;
using UnityEngine.AI;

namespace NextCrime.Story
{
    /// <summary>Ambient pedestrian brain with route following, autonomous NavMesh wandering and threat reactions.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AmbientPedestrianAI : MonoBehaviour
    {
        [SerializeField] private Transform[] route;
        [SerializeField] private float waitMin=1.5f,waitMax=5.5f;
        [SerializeField] private float arrivalDistance=1.2f;
        [SerializeField] private float wanderRadius=24f;
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParameter="Speed";
        private NavMeshAgent agent;
        private int routeIndex;
        private float waitUntil;
        private Transform player;
        private bool reacting,waiting;

        private void Awake(){agent=GetComponent<NavMeshAgent>();if(animator==null)animator=GetComponentInChildren<Animator>();}
        private void Start(){ChooseNextPoint();}
        private void Update()
        {
            if(player==null){var p=GameObject.FindGameObjectWithTag("Player");if(p!=null)player=p.transform;}
            if(player!=null&&Vector3.Distance(player.position,transform.position)<3f&&!reacting)
            {
                reacting=true;
                if(agent.isOnNavMesh)agent.isStopped=true;
                Vector3 look=player.position-transform.position;look.y=0;
                if(look.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(look),Time.deltaTime*3f);
            }
            else if(reacting&&player!=null&&Vector3.Distance(player.position,transform.position)>4.5f)
            {reacting=false;if(agent.isOnNavMesh)agent.isStopped=false;ChooseNextPoint();}
            if(!reacting&&agent.enabled&&agent.isOnNavMesh&&!agent.pathPending&&agent.remainingDistance<=arrivalDistance&&!waiting)
            {waiting=true;agent.isStopped=true;waitUntil=Time.time+Random.Range(waitMin,waitMax);}
            if(waiting&&Time.time>=waitUntil){waiting=false;ChooseNextPoint();}
            if(animator!=null)animator.SetFloat(speedParameter,agent.enabled&&agent.isOnNavMesh?agent.velocity.magnitude:0f);
        }
        private void ChooseNextPoint()
        {
            if(agent==null||!agent.enabled||!agent.isOnNavMesh)return;
            Vector3 destination=transform.position;
            if(route!=null&&route.Length>0)
            {
                bool found=false;
                for(int attempt=0;attempt<route.Length;attempt++)
                {
                    routeIndex=(routeIndex+1)%route.Length;
                    if(route[routeIndex]!=null){destination=route[routeIndex].position;found=true;break;}
                }
                if(!found)return;
            }
            else
            {
                Vector2 random=Random.insideUnitCircle*wanderRadius;
                Vector3 candidate=transform.position+new Vector3(random.x,0,random.y);
                if(!NavMesh.SamplePosition(candidate,out NavMeshHit hit,wanderRadius,NavMesh.AllAreas))return;
                destination=hit.position;
            }
            waiting=false;agent.isStopped=false;agent.SetDestination(destination);
        }
        public void OnDefeated(GameObject source)
        {
            reacting=true;
            waiting=false;
            if(agent!=null&&agent.enabled)
            {
                agent.isStopped=true;
                agent.enabled=false;
            }
            var body=GetComponent<Rigidbody>();
            if(body==null)body=gameObject.AddComponent<Rigidbody>();
            body.mass=72f;
            body.drag=1.6f;
            body.angularDrag=5f;
            body.interpolation=RigidbodyInterpolation.Interpolate;
        }

        public void ReactToThreat(Vector3 threatPosition)
        {
            if(agent==null||!agent.enabled||!agent.isOnNavMesh)return;
            Vector3 away=(transform.position-threatPosition).normalized;
            Vector3 candidate=transform.position+away*Random.Range(8f,16f);
            if(NavMesh.SamplePosition(candidate,out NavMeshHit hit,8f,NavMesh.AllAreas))
            {waiting=false;reacting=false;agent.isStopped=false;agent.SetDestination(hit.position);}
        }
    }
}