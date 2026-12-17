using UnityEngine;
using NextCrime;

namespace NextCrime.Vehicles
{
    /// <summary>Mobile-first arcade vehicle physics. Uses a Rigidbody and raycast suspension; no external vehicle package required.</summary>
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
        public float SpeedKph => body==null?0f:body.velocity.magnitude*3.6f;
        private void Awake()
        {
            seat=GetComponent<VehicleEnterExitController>();hud=FindObjectOfType<AndroidGameHUD>();
            body=GetComponent<Rigidbody>();body.mass=Mathf.Max(body.mass,100f);
            body.drag=.08f;body.angularDrag=2.8f;body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.centerOfMass=new Vector3(0,-.48f,0);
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
            Vector3 velocity=body.velocity;float forward=Vector3.Dot(velocity,transform.forward);
            bool grounded=Physics.Raycast(transform.position+Vector3.up*.25f,Vector3.down,groundRay,~0,QueryTriggerInteraction.Ignore);
            if(grounded)
            {
                if(throttle>0&&forward<maxSpeed/3.6f)body.AddForce(transform.forward*throttle*acceleration,ForceMode.Acceleration);
                else if(throttle<0&&forward>-reverseSpeed/3.6f)body.AddForce(transform.forward*throttle*reverseAcceleration,ForceMode.Acceleration);
                if(brake)body.AddForce(-velocity.normalized*brakePower,ForceMode.Acceleration);
                float grip=handbrake?handbrakeGrip:lateralGrip;
                Vector3 lateral=transform.right*Vector3.Dot(velocity,transform.right);
                body.AddForce(-lateral*grip,ForceMode.Acceleration);
                body.AddForce(Vector3.down*downForce,ForceMode.Acceleration);
                float speedFactor=Mathf.Clamp01(Mathf.Abs(forward)*3.6f/12f);
                float direction=forward>=-.2f?1f:-1f;
                body.MoveRotation(body.rotation*Quaternion.Euler(0,steer*steeringRate*speedFactor*direction*Time.fixedDeltaTime,0));
            }
            if(body.velocity.magnitude>maxSpeed/3.6f && forward>0)
                body.velocity=Vector3.Project(body.velocity,transform.forward)+Vector3.ProjectOnPlane(body.velocity,transform.forward).normalized*Mathf.Min(Vector3.ProjectOnPlane(body.velocity,transform.forward).magnitude,2f);
        }
        public void SetMobileInput(float steering,float accelerator,bool braking,bool handbraking)
        { steer=Mathf.Clamp(steering,-1,1);throttle=Mathf.Clamp(accelerator,-1,1);brake=braking;handbrake=handbraking; }
    }
}