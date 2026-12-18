using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Procedural locomotion driver for the imported Rafi/Kamran FBX skeleton.</summary>
    [DisallowMultipleComponent]
    public sealed class NextCrimeCharacterAnimationDriver : MonoBehaviour
    {
        private CharacterController controller;
        private Transform chest, head, leftUpperArm, leftForearm, rightUpperArm, rightForearm;
        private Transform leftThigh, leftCalf, rightThigh, rightCalf;
        private Quaternion chestRest, headRest, lArmRest, lForearmRest, rArmRest, rForearmRest;
        private Quaternion lThighRest, lCalfRest, rThighRest, rCalfRest;
        private Vector3 chestPosition;
        private float gait, footstepTimer;
        private Vector3 lastPosition;
        private bool hasLastPosition;
        private bool initialized;

        public void Initialize()
        {
            if(initialized)return;
            initialized=true;
            controller=GetComponent<CharacterController>();
            chest=FindBone("chest");
            head=FindBone("head");
            leftUpperArm=FindBone("upper_arm.L");
            leftForearm=FindBone("forearm.L");
            rightUpperArm=FindBone("upper_arm.R");
            rightForearm=FindBone("forearm.R");
            leftThigh=FindBone("thigh.L");
            leftCalf=FindBone("calf.L");
            rightThigh=FindBone("thigh.R");
            rightCalf=FindBone("calf.R");
            if(chest==null||head==null||leftUpperArm==null||rightUpperArm==null||
                leftThigh==null||rightThigh==null)
            {
                Debug.LogWarning("[NextCrime] Imported character rig is missing required bones: "+name);
                enabled=false;
                return;
            }
            chestRest=chest.localRotation;
            headRest=head.localRotation;
            lArmRest=leftUpperArm.localRotation;
            rArmRest=rightUpperArm.localRotation;
            if(leftForearm!=null)lForearmRest=leftForearm.localRotation;
            if(rightForearm!=null)rForearmRest=rightForearm.localRotation;
            lThighRest=leftThigh.localRotation;
            rThighRest=rightThigh.localRotation;
            if(leftCalf!=null)lCalfRest=leftCalf.localRotation;
            if(rightCalf!=null)rCalfRest=rightCalf.localRotation;
            chestPosition=chest.localPosition;
        }

        private Transform FindBone(string boneName)
        {
            foreach(var candidate in GetComponentsInChildren<Transform>(true))
                if(candidate.name==boneName)return candidate;
            return null;
        }

        private void LateUpdate()
        {
            if(!initialized||!enabled)return;
            float speed=controller!=null?controller.velocity.magnitude:0f;
            if(controller==null)
            {
                if(hasLastPosition&&Time.deltaTime>0f)speed=(transform.position-lastPosition).magnitude/Time.deltaTime;
                lastPosition=transform.position;
                hasLastPosition=true;
            }
            float weight=Mathf.Clamp01(speed/2.5f);
            gait+=Time.deltaTime*Mathf.Lerp(1.5f,8.2f,weight);
            float swing=Mathf.Sin(gait)*34f*weight;
            leftUpperArm.localRotation=lArmRest*Quaternion.Euler(0f,0f,swing);
            rightUpperArm.localRotation=rArmRest*Quaternion.Euler(0f,0f,-swing);
            if(leftForearm!=null)leftForearm.localRotation=lForearmRest*Quaternion.Euler(-12f*weight,0f,0f);
            if(rightForearm!=null)rightForearm.localRotation=rForearmRest*Quaternion.Euler(-12f*weight,0f,0f);
            leftThigh.localRotation=lThighRest*Quaternion.Euler(-swing,0f,0f);
            rightThigh.localRotation=rThighRest*Quaternion.Euler(swing,0f,0f);
            if(leftCalf!=null)leftCalf.localRotation=lCalfRest*Quaternion.Euler(Mathf.Max(0f,swing)*.55f,0f,0f);
            if(rightCalf!=null)rightCalf.localRotation=rCalfRest*Quaternion.Euler(Mathf.Max(0f,-swing)*.55f,0f,0f);
            chest.localRotation=chestRest*Quaternion.Euler(Mathf.Sin(gait*2f)*1.2f*weight,0f,0f);
            chest.localPosition=chestPosition+Vector3.up*(Mathf.Abs(Mathf.Sin(gait*2f))*.012f*weight);
            head.localRotation=headRest*Quaternion.Euler(0f,Mathf.Sin(Time.time*.45f)*1.8f,0f);
            if(weight>.15f)
            {
                footstepTimer+=Time.deltaTime;
                if(footstepTimer>=Mathf.Lerp(.58f,.32f,weight))
                {
                    footstepTimer=0f;
                    if(NextCrime.Audio.NextCrimeAudioSystem.Instance!=null)
                        NextCrime.Audio.NextCrimeAudioSystem.Instance.PlayFootstep(transform.position,.22f);
                }
            }
            else footstepTimer=0f;
        }
    }
}