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
        [SerializeField] private float touchSensitivity=.30f;
        [SerializeField] private float minPitch=-12f,maxPitch=62f;
        public float TouchSensitivity => touchSensitivity;
        private const string SensitivityKey="NextCrime.Camera.Sensitivity";
        private Transform target;
        private float yaw,pitch=12f;
        private void Awake(){touchSensitivity=PlayerPrefs.GetFloat(SensitivityKey,touchSensitivity);}
        public void SetTarget(Transform value){target=value;if(value!=null)yaw=value.eulerAngles.y;}
        public void CycleTouchSensitivity()
        {
            touchSensitivity=touchSensitivity>=.46f?.20f:(touchSensitivity>=.28f?.34f:.50f);
            PlayerPrefs.SetFloat(SensitivityKey,touchSensitivity);
            PlayerPrefs.Save();
        }

        private void LateUpdate()
        {
            if(target==null)return;
            Vector2 look=AndroidMobileInput.Look;
            AndroidMobileInput.Look=Vector2.zero;
            yaw+=look.x*touchSensitivity;
            pitch=Mathf.Clamp(pitch-look.y*touchSensitivity,minPitch,maxPitch);
            Vector3 lookPoint=target.position+Vector3.up*lookHeight;
            Quaternion orbit=Quaternion.Euler(pitch,yaw,0f);
            Vector3 desired=lookPoint+orbit*new Vector3(0,0,-offset.magnitude);
            Vector3 ray=desired-lookPoint;float distance=ray.magnitude;
            if(distance>.001f&&Physics.SphereCast(lookPoint,collisionRadius,ray.normalized,
                out RaycastHit hit,distance,collisionMask,QueryTriggerInteraction.Ignore))
                desired=lookPoint+ray.normalized*Mathf.Max(.35f,hit.distance-.12f);
            float followBlend=1-Mathf.Exp(-followSharpness*Time.deltaTime);
            transform.position=Vector3.Lerp(transform.position,desired,followBlend);
            Quaternion rotation=Quaternion.LookRotation(lookPoint+Vector3.up*.15f-transform.position,Vector3.up);
            float lookBlend=1-Mathf.Exp(-lookSharpness*Time.deltaTime);
            transform.rotation=Quaternion.Slerp(transform.rotation,rotation,lookBlend);
        }
    }
}
