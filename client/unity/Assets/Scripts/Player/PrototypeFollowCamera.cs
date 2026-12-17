using UnityEngine;

namespace NextCrime
{
    public sealed class PrototypeFollowCamera : MonoBehaviour
    {
        [SerializeField] private Vector3 offset=new Vector3(0,3.3f,-6.5f);
        [SerializeField,Min(1f)] private float followSharpness=10f;
        [SerializeField,Min(1f)] private float lookSharpness=12f;
        [SerializeField] private float lookHeight=1.45f;
        [SerializeField] private float collisionRadius=.22f;
        [SerializeField] private LayerMask collisionMask=~0;
        private Transform target;
        public void SetTarget(Transform value){target=value;}

        private void LateUpdate()
        {
            if(target==null)return;
            Vector3 lookPoint=target.position+Vector3.up*lookHeight;
            Vector3 desired=target.position+target.rotation*offset;
            Vector3 ray=desired-lookPoint;float distance=ray.magnitude;
            if(distance>.001f&&Physics.SphereCast(lookPoint,collisionRadius,ray.normalized,
                out RaycastHit hit,distance,collisionMask,QueryTriggerInteraction.Ignore))
                desired=lookPoint+ray.normalized*Mathf.Max(.35f,hit.distance-.12f);
            float followBlend=1-Mathf.Exp(-followSharpness*Time.deltaTime);
            transform.position=Vector3.Lerp(transform.position,desired,followBlend);
            Quaternion rotation=Quaternion.LookRotation(lookPoint-transform.position,Vector3.up);
            float lookBlend=1-Mathf.Exp(-lookSharpness*Time.deltaTime);
            transform.rotation=Quaternion.Slerp(transform.rotation,rotation,lookBlend);
        }
    }
}