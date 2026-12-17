using UnityEngine;

namespace NextCrime
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeThirdPersonController : MonoBehaviour
    {
        [SerializeField,Min(1f)] private float moveSpeed=5.2f;
        [SerializeField,Min(1f)] private float sprintSpeed=8.2f;
        [SerializeField,Min(1f)] private float rotationSpeed=14f;
        [SerializeField] private float gravity=-22f;
        private CharacterController characterController;
        private Vector3 verticalVelocity;
        private Transform view;

        private void Awake(){characterController=GetComponent<CharacterController>();}
        private void Start()
        {
            if(Camera.main!=null)view=Camera.main.transform;
            else {var camera=FindObjectOfType<Camera>();if(camera!=null)view=camera.transform;}
        }

        private void Update()
        {
            if(view==null)return;
            float h=Input.GetAxisRaw("Horizontal"),v=Input.GetAxisRaw("Vertical");
            Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
            Vector3 right=Vector3.ProjectOnPlane(view.right,Vector3.up).normalized;
            Vector3 direction=Vector3.ClampMagnitude(forward*v+right*h,1f);
            float speed=Input.GetKey(KeyCode.LeftShift)?sprintSpeed:moveSpeed;
            if(direction.sqrMagnitude>.001f)
            {
                Quaternion target=Quaternion.LookRotation(direction,Vector3.up);
                transform.rotation=Quaternion.Slerp(transform.rotation,target,rotationSpeed*Time.deltaTime);
            }
            if(characterController.isGrounded&&verticalVelocity.y<0)verticalVelocity.y=-2;
            verticalVelocity.y+=gravity*Time.deltaTime;
            characterController.Move((direction*speed+verticalVelocity)*Time.deltaTime);
        }
    }
}