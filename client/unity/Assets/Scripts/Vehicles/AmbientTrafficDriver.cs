using UnityEngine;

namespace NextCrime.Vehicles
{
    /// <summary>Waypoint-driven traffic. Generated vehicle meshes face local +X, so transform.right is their forward axis.</summary>
    public sealed class AmbientTrafficDriver : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float cruiseSpeed=8f;
        [SerializeField] private float acceleration=5f;
        [SerializeField] private float braking=12f;
        [SerializeField] private float turnSpeed=4f;
        [SerializeField] private float waypointRadius=3f;
        [SerializeField] private float obstacleDistance=7f;
        [SerializeField] private LayerMask obstacleMask=~0;
        private int index;
        private bool stoppedForObstacle;
        private float currentSpeed;
        private Rigidbody body;

        private Vector3 ForwardAxis => transform.right;
        private void Awake(){body=GetComponent<Rigidbody>();}
        private void FixedUpdate()
        {
            if(waypoints==null||waypoints.Length==0)return;
            Transform target=waypoints[index];
            if(target==null){Advance();return;}
            Vector3 direction=target.position-transform.position;direction.y=0;
            if(direction.magnitude<waypointRadius){Advance();return;}
            Vector3 forward=ForwardAxis;
            Vector3 origin=transform.position+forward*1.8f+Vector3.up*.75f;
            stoppedForObstacle=Physics.Raycast(origin,forward,out RaycastHit hit,obstacleDistance,obstacleMask,QueryTriggerInteraction.Ignore)
                &&hit.transform!=transform&&!hit.transform.IsChildOf(transform);
            float targetSpeed=stoppedForObstacle?0f:cruiseSpeed;
            currentSpeed=Mathf.MoveTowards(currentSpeed,targetSpeed,(stoppedForObstacle?braking:acceleration)*Time.fixedDeltaTime);
            Quaternion rotation=Quaternion.LookRotation(direction.normalized,Vector3.up)*Quaternion.Euler(0f,-90f,0f);
            if(body!=null&&!body.isKinematic)
            {
                body.MoveRotation(Quaternion.Slerp(body.rotation,rotation,turnSpeed*Time.fixedDeltaTime));
                body.MovePosition(body.position+ForwardAxis*currentSpeed*Time.fixedDeltaTime);
            }
            else
            {
                transform.rotation=Quaternion.Slerp(transform.rotation,rotation,turnSpeed*Time.fixedDeltaTime);
                transform.position+=ForwardAxis*currentSpeed*Time.fixedDeltaTime;
            }
        }
        private void Advance(){index=(index+1)%waypoints.Length;}
        public void SetWaypoints(Transform[] points,int startIndex=0){waypoints=points;index=points!=null&&points.Length>0?Mathf.Abs(startIndex)%points.Length:0;}
        public void StopTraffic(){stoppedForObstacle=true;currentSpeed=0;if(body!=null)body.velocity=Vector3.zero;}
    }
}