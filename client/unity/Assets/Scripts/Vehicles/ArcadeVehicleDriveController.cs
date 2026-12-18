using UnityEngine;
using NextCrime;

namespace NextCrime.Vehicles
{
    /// <summary>Mobile-first arcade vehicle physics. Generated Blender vehicles face local +X, which maps to Unity transform.right.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ArcadeVehicleDriveController : MonoBehaviour
    {
        [Header("Driving")]
        [SerializeField] private float acceleration=19f, reverseAcceleration=9f, maxSpeed=42f, reverseSpeed=12f;
        [SerializeField] private float steeringRate=95f, lateralGrip=7.5f, brakePower=28f, handbrakeGrip=1.4f;
        [Header("Grounding")]
        [SerializeField] private float groundRay=1.15f, downForce=18f;
        private Rigidbody body;
        private float throttle,steer;
        private VehicleEnterExitController seat;
        private AndroidGameHUD hud;
        private bool brake,handbrake;
        private Vector3 ForwardAxis => transform.right;
        private Vector3 LateralAxis => transform.forward;
        public float SpeedKph => body==null?0f:body.velocity.magnitude*3.6f;
        private void Awake()
        {
            seat=GetComponent<VehicleEnterExitController>();hud=FindObjectOfType<AndroidGameHUD>();
            body=GetComponent<Rigidbody>();
            bool motorcycle=name.ToLowerInvariant().Contains("bike")||name.ToLowerInvariant().Contains("motorcycle");
            body.mass=Mathf.Max(body.mass,100f);
            body.drag=.08f;body.angularDrag=2.8f;body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.constraints|=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            body.maxAngularVelocity=3f;
            body.centerOfMass=motorcycle?new Vector3(0,-.22f,0):new Vector3(0,-.48f,0);
            if(motorcycle){maxSpeed=48f;reverseSpeed=8f;steeringRate=105f;lateralGrip=5.2f;}
        }
        private void Update()
        {
            if(seat!=null&&!seat.IsOccupied){throttle=steer=0;return;}
            throttle=Mathf.Clamp(AndroidMobileInput.Throttle+Input.GetAxisRaw("Vertical"),-1f,1f);
            steer=Mathf.Clamp(AndroidMobileInput.Steering+Input.GetAxisRaw("Horizontal"),-1f,1f);
            brake=AndroidMobileInput.BrakeHeld||Input.GetKey(KeyCode.Space);
            handbrake=AndroidMobileInput.HandbrakeHeld||Input.GetKey(KeyCode.LeftShift);
        }
        private void FixedUpdate()
        {
            if(body==null)return;
            if(hud==null)hud=FindObjectOfType<AndroidGameHUD>();
            if(seat!=null&&seat.IsOccupied&&hud!=null)hud.SetVehicleSpeed(SpeedKph);
            Vector3 velocity=body.velocity;
            Vector3 forwardAxis=ForwardAxis;
            Vector3 lateralAxis=LateralAxis;
            float forward=Vector3.Dot(velocity,forwardAxis);
            bool grounded=Physics.Raycast(transform.position+Vector3.up*.25f,Vector3.down,groundRay,~0,QueryTriggerInteraction.Ignore);
            if(grounded)
            {
                if(throttle>0&&forward<maxSpeed/3.6f)body.AddForce(forwardAxis*throttle*acceleration,ForceMode.Acceleration);
                else if(throttle<0&&forward>-reverseSpeed/3.6f)body.AddForce(forwardAxis*throttle*reverseAcceleration,ForceMode.Acceleration);
                if(brake&&velocity.sqrMagnitude>.01f)body.AddForce(-velocity.normalized*brakePower,ForceMode.Acceleration);
                float grip=handbrake?handbrakeGrip:lateralGrip;
                Vector3 lateral=lateralAxis*Vector3.Dot(velocity,lateralAxis);
                body.AddForce(-lateral*grip,ForceMode.Acceleration);
                body.AddForce(Vector3.down*downForce,ForceMode.Acceleration);
                float speedFactor=Mathf.Clamp01(Mathf.Abs(forward)*3.6f/12f);
                float direction=forward>=-.2f?1f:-1f;
                body.MoveRotation(body.rotation*Quaternion.Euler(0,steer*steeringRate*speedFactor*direction*Time.fixedDeltaTime,0));
            }
            if(Mathf.Abs(forward)>maxSpeed/3.6f)
            {
                float capped=Mathf.Sign(forward)*maxSpeed/3.6f;
                Vector3 lateralVelocity=Vector3.ProjectOnPlane(velocity,forwardAxis);
                body.velocity=forwardAxis*capped+Vector3.ClampMagnitude(lateralVelocity,handbrake?4f:2f);
            }
        }
        public void SetMobileInput(float steering,float accelerator,bool braking,bool handbraking)
        { steer=Mathf.Clamp(steering,-1,1);throttle=Mathf.Clamp(accelerator,-1,1);brake=braking;handbrake=handbraking; }
    }
}