using System.Collections.Generic;
using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>
    /// Builds a compact skinned humanoid from authored mesh primitives and a real
    /// transform skeleton. The render geometry is weighted to bones; animation
    /// drives the skeleton rather than rotating detached scene props.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NextCrimeHumanoidRig : MonoBehaviour
    {
        private readonly List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
        private Transform hips, spine, chest, neck, head;
        private Transform leftUpperArm, leftForearm, rightUpperArm, rightForearm;
        private Transform leftThigh, leftCalf, rightThigh, rightCalf;
        private Quaternion lArmRest, rArmRest, lForearmRest, rForearmRest;
        private Quaternion lThighRest, rThighRest, lCalfRest, rCalfRest;
        private Vector3 chestRest;
        private CharacterController controller;
        private float gait;
        private float footstepTimer;
        private bool built;

        public void Build(string identity)
        {
            if (built) return;
            built = true;
            controller = GetComponent<CharacterController>();
            bool kamran = identity != null && identity.ToUpperInvariant().Contains("KAMRAN");
            Color jacketColor = kamran ? new Color(.20f,.13f,.10f) : new Color(.055f,.20f,.34f);
            Color pantsColor = new Color(.035f,.052f,.075f);
            Color skinColor = kamran ? new Color(.48f,.31f,.23f) : new Color(.64f,.43f,.31f);
            Color hairColor = kamran ? new Color(.025f,.018f,.014f) : new Color(.055f,.032f,.021f);
            var jacket = MakeMaterial("NC Rig | tailored jacket", jacketColor, .08f, .48f);
            var pants = MakeMaterial("NC Rig | trousers", pantsColor, .02f, .78f);
            var skin = MakeMaterial("NC Rig | skin", skinColor, .0f, .72f);
            var hair = MakeMaterial("NC Rig | hair", hairColor, .01f, .86f);
            var shirt = MakeMaterial("NC Rig | shirt", new Color(.82f,.82f,.77f), .0f, .64f);
            var shoe = MakeMaterial("NC Rig | leather", new Color(.018f,.023f,.03f), .16f, .34f);
            var metal = MakeMaterial("NC Rig | hardware", new Color(.48f,.58f,.66f), .72f, .26f);

            BuildSkeleton();
            AddPart("Torso", PrimitiveType.Capsule, new Vector3(0,1.27f,0), Quaternion.identity,
                new Vector3(.50f,.43f,.30f), chest, jacket);
            AddPart("Shirt", PrimitiveType.Cube, new Vector3(0,1.29f,.275f), Quaternion.identity,
                new Vector3(.20f,.39f,.035f), chest, shirt);
            AddPart("Left Lapel", PrimitiveType.Cube, new Vector3(-.12f,1.47f,.285f), Quaternion.Euler(0,0,-17),
                new Vector3(.105f,.34f,.035f), chest, jacket);
            AddPart("Right Lapel", PrimitiveType.Cube, new Vector3(.12f,1.47f,.285f), Quaternion.Euler(0,0,17),
                new Vector3(.105f,.34f,.035f), chest, jacket);
            AddPart("Jacket Zipper", PrimitiveType.Cube, new Vector3(0,1.22f,.315f), Quaternion.identity,
                new Vector3(.012f,.35f,.012f), chest, metal);
            AddPart("Head", PrimitiveType.Sphere, new Vector3(0,1.98f,0), Quaternion.identity,
                new Vector3(.29f,.35f,.27f), head, skin);
            AddPart("Hair", PrimitiveType.Sphere, new Vector3(0,2.12f,-.015f), Quaternion.identity,
                new Vector3(.30f,.19f,.28f), head, hair);
            AddPart("Hair Back", PrimitiveType.Sphere, new Vector3(0,1.96f,-.19f), Quaternion.identity,
                new Vector3(.29f,.28f,.13f), head, hair);
            foreach (float x in new[]{-.115f,.115f})
            {
                AddPart("Eye", PrimitiveType.Sphere, new Vector3(x,2.01f,.235f), Quaternion.identity,
                    new Vector3(.055f,.035f,.022f), head, shirt);
                AddPart("Pupil", PrimitiveType.Sphere, new Vector3(x,2.01f,.254f), Quaternion.identity,
                    new Vector3(.022f,.026f,.012f), head, hair);
                AddPart("Brow", PrimitiveType.Cube, new Vector3(x,2.075f,.23f), Quaternion.identity,
                    new Vector3(.075f,.014f,.018f), head, hair);
            }
            AddPart("Nose", PrimitiveType.Sphere, new Vector3(0,1.965f,.25f), Quaternion.identity,
                new Vector3(.045f,.065f,.045f), head, skin);
            AddPart("Mouth", PrimitiveType.Cube, new Vector3(0,1.875f,.239f), Quaternion.identity,
                new Vector3(.07f,.012f,.012f), head, hair);

            AddPart("Left Upper Sleeve", PrimitiveType.Capsule, new Vector3(-.39f,1.43f,0), Quaternion.Euler(0,0,-8),
                new Vector3(.17f,.29f,.17f), leftUpperArm, jacket);
            AddPart("Left Forearm", PrimitiveType.Capsule, new Vector3(-.52f,1.13f,0), Quaternion.identity,
                new Vector3(.145f,.26f,.145f), leftForearm, jacket);
            AddPart("Left Hand", PrimitiveType.Sphere, new Vector3(-.55f,.91f,.01f), Quaternion.identity,
                new Vector3(.105f,.12f,.10f), leftForearm, skin);
            AddPart("Right Upper Sleeve", PrimitiveType.Capsule, new Vector3(.39f,1.43f,0), Quaternion.Euler(0,0,8),
                new Vector3(.17f,.29f,.17f), rightUpperArm, jacket);
            AddPart("Right Forearm", PrimitiveType.Capsule, new Vector3(.52f,1.13f,0), Quaternion.identity,
                new Vector3(.145f,.26f,.145f), rightForearm, jacket);
            AddPart("Right Hand", PrimitiveType.Sphere, new Vector3(.55f,.91f,.01f), Quaternion.identity,
                new Vector3(.105f,.12f,.10f), rightForearm, skin);
            AddPart("Left Thigh", PrimitiveType.Capsule, new Vector3(-.16f,.70f,0), Quaternion.identity,
                new Vector3(.19f,.32f,.19f), leftThigh, pants);
            AddPart("Left Calf", PrimitiveType.Capsule, new Vector3(-.16f,.30f,0), Quaternion.identity,
                new Vector3(.15f,.28f,.15f), leftCalf, pants);
            AddPart("Left Shoe", PrimitiveType.Cube, new Vector3(-.16f,.075f,.10f), Quaternion.identity,
                new Vector3(.22f,.12f,.38f), leftCalf, shoe);
            AddPart("Right Thigh", PrimitiveType.Capsule, new Vector3(.16f,.70f,0), Quaternion.identity,
                new Vector3(.19f,.32f,.19f), rightThigh, pants);
            AddPart("Right Calf", PrimitiveType.Capsule, new Vector3(.16f,.30f,0), Quaternion.identity,
                new Vector3(.15f,.28f,.15f), rightCalf, pants);
            AddPart("Right Shoe", PrimitiveType.Cube, new Vector3(.16f,.075f,.10f), Quaternion.identity,
                new Vector3(.22f,.12f,.38f), rightCalf, shoe);

            lArmRest=leftUpperArm.localRotation; rArmRest=rightUpperArm.localRotation;
            lForearmRest=leftForearm.localRotation; rForearmRest=rightForearm.localRotation;
            lThighRest=leftThigh.localRotation; rThighRest=rightThigh.localRotation;
            lCalfRest=leftCalf.localRotation; rCalfRest=rightCalf.localRotation;
            chestRest=chest.localPosition;
        }

        private void BuildSkeleton()
        {
            hips=Bone("NC_Hips",transform,new Vector3(0,.92f,0));
            spine=Bone("NC_Spine",hips,new Vector3(0,.16f,0));
            chest=Bone("NC_Chest",spine,new Vector3(0,.22f,0));
            neck=Bone("NC_Neck",chest,new Vector3(0,.32f,0));
            head=Bone("NC_Head",neck,new Vector3(0,.13f,0));
            leftUpperArm=Bone("NC_LeftUpperArm",chest,new Vector3(-.31f,.13f,0));
            leftForearm=Bone("NC_LeftForearm",leftUpperArm,new Vector3(-.22f,-.20f,0));
            rightUpperArm=Bone("NC_RightUpperArm",chest,new Vector3(.31f,.13f,0));
            rightForearm=Bone("NC_RightForearm",rightUpperArm,new Vector3(.22f,-.20f,0));
            leftThigh=Bone("NC_LeftThigh",hips,new Vector3(-.15f,-.06f,0));
            leftCalf=Bone("NC_LeftCalf",leftThigh,new Vector3(0,-.36f,0));
            rightThigh=Bone("NC_RightThigh",hips,new Vector3(.15f,-.06f,0));
            rightCalf=Bone("NC_RightCalf",rightThigh,new Vector3(0,-.36f,0));
        }

        private static Transform Bone(string name,Transform parent,Vector3 localPosition)
        {
            var bone=new GameObject(name).transform;
            bone.SetParent(parent,false);
            bone.localPosition=localPosition;
            bone.localRotation=Quaternion.identity;
            return bone;
        }

        private void AddPart(string partName,PrimitiveType primitive,Vector3 position,Quaternion rotation,
            Vector3 scale,Transform bone,Material material)
        {
            var source=GameObject.CreatePrimitive(primitive);
            source.name="NC Rig Mesh Source";
            source.transform.SetParent(transform,false);
            source.transform.localPosition=position;
            source.transform.localRotation=rotation;
            source.transform.localScale=scale;
            var filter=source.GetComponent<MeshFilter>();
            var mesh=Instantiate(filter.sharedMesh);
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            for(int i=0;i<vertices.Length;i++)
            {
                vertices[i]=transform.InverseTransformPoint(source.transform.TransformPoint(vertices[i]));
                if(normals!=null&&normals.Length==vertices.Length)
                    normals[i]=transform.InverseTransformDirection(source.transform.TransformDirection(normals[i])).normalized;
            }
            mesh.vertices=vertices;
            if(normals!=null&&normals.Length==vertices.Length)mesh.normals=normals;
            mesh.RecalculateBounds();
            var weights=new BoneWeight[vertices.Length];
            for(int i=0;i<weights.Length;i++){weights[i].boneIndex0=0;weights[i].weight0=1f;}
            mesh.boneWeights=weights;
            var rendererObject=new GameObject("NC Rig | "+partName);
            rendererObject.transform.SetParent(transform,false);
            var renderer=rendererObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=mesh;
            renderer.sharedMaterial=material;
            renderer.bones=new[]{bone};
            renderer.rootBone=hips;
            mesh.bindposes=new[]{bone.worldToLocalMatrix*renderer.transform.localToWorldMatrix};
            renderer.localBounds=mesh.bounds;
            renderer.updateWhenOffscreen=false;
            renderers.Add(renderer);
            Destroy(source);
        }

        private static Material MakeMaterial(string name,Color color,float metallic,float roughness)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",1f-roughness);
            return material;
        }

        private void LateUpdate()
        {
            if(!built)return;
            float speed=controller!=null?controller.velocity.magnitude:0f;
            float weight=Mathf.Clamp01(speed/2.4f);
            gait+=Time.deltaTime*Mathf.Lerp(1.5f,8.2f,weight);
            float swing=Mathf.Sin(gait)*34f*weight;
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
            leftUpperArm.localRotation=lArmRest*Quaternion.Euler(swing,0,-5f);
            rightUpperArm.localRotation=rArmRest*Quaternion.Euler(-swing,0,5f);
            leftForearm.localRotation=lForearmRest*Quaternion.Euler(-12f*weight,0,0);
            rightForearm.localRotation=rForearmRest*Quaternion.Euler(-12f*weight,0,0);
            leftThigh.localRotation=lThighRest*Quaternion.Euler(-swing,0,0);
            rightThigh.localRotation=rThighRest*Quaternion.Euler(swing,0,0);
            leftCalf.localRotation=lCalfRest*Quaternion.Euler(Mathf.Max(0f,swing)*.55f,0,0);
            rightCalf.localRotation=rCalfRest*Quaternion.Euler(Mathf.Max(0f,-swing)*.55f,0,0);
            chest.localPosition=chestRest+Vector3.up*(Mathf.Abs(Mathf.Sin(gait*2f))*.018f*weight);
            head.localRotation=Quaternion.Euler(0f,Mathf.Sin(Time.time*.45f)*1.8f,0f);
        }
    }
}