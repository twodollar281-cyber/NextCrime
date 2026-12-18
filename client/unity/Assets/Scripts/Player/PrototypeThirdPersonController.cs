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
            Vector2 touch=AndroidMobileInput.Move;
            if(touch.sqrMagnitude>.0025f){h=touch.x;v=touch.y;}
            Vector3 forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
            Vector3 right=Vector3.ProjectOnPlane(view.right,Vector3.up).normalized;
            Vector3 direction=Vector3.ClampMagnitude(forward*v+right*h,1f);
            bool sprint=AndroidMobileInput.SprintHeld||Input.GetKey(KeyCode.LeftShift);
            float speed=sprint?sprintSpeed:moveSpeed;
            if(direction.sqrMagnitude>.001f)
            {
                Quaternion target=Quaternion.LookRotation(direction,Vector3.up);
                transform.rotation=Quaternion.Slerp(transform.rotation,target,rotationSpeed*Time.deltaTime);
            }
            if(characterController.isGrounded&&verticalVelocity.y<0)verticalVelocity.y=-2;
            if(characterController.isGrounded && (AndroidMobileInput.ConsumeJump() || Input.GetButtonDown("Jump"))) verticalVelocity.y=7.5f;
            verticalVelocity.y+=gravity*Time.deltaTime;
            characterController.Move((direction*speed+verticalVelocity)*Time.deltaTime);
        }
    }
}
