using UnityEngine;

namespace NextCrime.Vehicles
{
    /// <summary>Simple lane waypoint traffic driver for ambient city vehicles.</summary>
    public sealed class AmbientTrafficDriver : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float cruiseSpeed=8f;
        [SerializeField] private float turnSpeed=4f;
        [SerializeField] private float waypointRadius=3f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private LayerMask obstacleMask=~0;
        private int index;
        private bool stoppedForObstacle;
        private Rigidbody body;

        private void Awake(){body=GetComponent<Rigidbody>();}
        private void FixedUpdate()
        {
            if(waypoints==null||waypoints.Length==0)return;
            Transform target=waypoints[index];if(target==null){Advance();return;}
            Vector3 direction=target.position-transform.position;direction.y=0;
            if(direction.magnitude<waypointRadius){Advance();return;}
            if(Physics.Raycast(transform.position+Vector3.up*.7f,transform.forward,5.5f,obstacleMask,QueryTriggerInteraction.Ignore))
            {stoppedForObstacle=true;return;}
            stoppedForObstacle=false;
            Quaternion rotation=Quaternion.LookRotation(direction.normalized,Vector3.up);
            if(body!=null&& !body.isKinematic)
            {
                body.MoveRotation(Quaternion.Slerp(body.rotation,rotation,turnSpeed*Time.fixedDeltaTime));
                body.MovePosition(body.position+transform.forward*cruiseSpeed*Time.fixedDeltaTime);
            }
            else
            {
                transform.rotation=Quaternion.Slerp(transform.rotation,rotation,turnSpeed*Time.fixedDeltaTime);
                transform.position+=transform.forward*cruiseSpeed*Time.fixedDeltaTime;
            }
        }
        private void Advance(){index=(index+1)%waypoints.Length;}
        public void SetWaypoints(Transform[] points){waypoints=points;index=0;}
        public void StopTraffic(){stoppedForObstacle=true;if(body!=null)body.velocity=Vector3.zero;}
    }
}