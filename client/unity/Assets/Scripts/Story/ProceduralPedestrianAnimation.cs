using UnityEngine;
using UnityEngine.AI;

namespace NextCrime.Story
{
    /// <summary>Lightweight procedural gait for placeholder citizens and NPC drivers when no rigged clip is assigned.</summary>
    public sealed class ProceduralPedestrianAnimation : MonoBehaviour
    {
        [SerializeField] private Transform torso,leftArm,rightArm,leftLeg,rightLeg,head;
        [SerializeField] private float gaitFrequency=7.5f;
        private NavMeshAgent agent;
        private Vector3 torsoRest,headRest;
        private Quaternion leftArmRest,rightArmRest,leftLegRest,rightLegRest;
        private float phase;
        private bool restPoseCaptured;

        public void Configure(Transform body,Transform lArm,Transform rArm,Transform lLeg,Transform rLeg,Transform headBone)
        {
            torso=body;leftArm=lArm;rightArm=rArm;leftLeg=lLeg;rightLeg=rLeg;head=headBone;
            CaptureRestPose();
            restPoseCaptured=true;
        }
        private void Awake(){agent=GetComponent<NavMeshAgent>();}
        private void Start(){if(agent==null)agent=GetComponent<NavMeshAgent>();if(!restPoseCaptured){CaptureRestPose();restPoseCaptured=true;}}
        private void CaptureRestPose()
        {
            if(torso!=null)torsoRest=torso.localPosition;
            if(head!=null)headRest=head.localPosition;
            if(leftArm!=null)leftArmRest=leftArm.localRotation;
            if(rightArm!=null)rightArmRest=rightArm.localRotation;
            if(leftLeg!=null)leftLegRest=leftLeg.localRotation;
            if(rightLeg!=null)rightLegRest=rightLeg.localRotation;
        }
        private void Update()
        {
            float speed=agent!=null&&agent.enabled&&agent.isOnNavMesh?agent.velocity.magnitude:0f;
            float weight=Mathf.Clamp01(speed/1.8f);
            phase+=Time.deltaTime*gaitFrequency*Mathf.Lerp(.25f,1.3f,weight);
            float swing=Mathf.Sin(phase)*35f*weight;
            if(leftArm!=null)leftArm.localRotation=leftArmRest*Quaternion.Euler(swing,0,0);
            if(rightArm!=null)rightArm.localRotation=rightArmRest*Quaternion.Euler(-swing,0,0);
            if(leftLeg!=null)leftLeg.localRotation=leftLegRest*Quaternion.Euler(-swing,0,0);
            if(rightLeg!=null)rightLeg.localRotation=rightLegRest*Quaternion.Euler(swing,0,0);
            if(torso!=null)torso.localPosition=torsoRest+Vector3.up*(Mathf.Abs(Mathf.Sin(phase*2f))*.035f*weight);
            if(head!=null)head.localPosition=headRest+Vector3.up*(Mathf.Sin(phase*2f)*.018f*weight);
        }
    }
}