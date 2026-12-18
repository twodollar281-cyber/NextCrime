using UnityEngine;

namespace NextCrime.Story
{
    /// <summary>Runtime-built original protagonist visual, replacing the grey capsule while retaining its controller.</summary>
    [DisallowMultipleComponent]
    public sealed class StoryProtagonistVisual : MonoBehaviour
    {
        private bool built;
        private Transform leftArm,rightArm,leftLeg,rightLeg,torso;
        private Vector3 torsoRest;
        private Quaternion leftArmRest,rightArmRest,leftLegRest,rightLegRest;
        private CharacterController controller;
        private float phase;

        public void Build()
        {
            if(built)return;
            built=true;
            controller=GetComponent<CharacterController>();
            var rootRenderer=GetComponent<Renderer>();
            if(rootRenderer!=null)rootRenderer.enabled=false;
            var skin=Mat("NC Skin",new Color(.63f,.43f,.31f),.05f,.72f);
            var hair=Mat("NC Hair",new Color(.035f,.027f,.025f),.02f,.84f);
            var jacket=Mat("NC Jacket",new Color(.08f,.24f,.38f),.12f,.56f);
            var shirt=Mat("NC Shirt",new Color(.78f,.79f,.76f),0f,.65f);
            var pants=Mat("NC Trousers",new Color(.045f,.065f,.09f),.02f,.82f);
            var shoes=Mat("NC Shoes",new Color(.025f,.03f,.04f),.1f,.55f);
            var metal=Mat("NC Accessories",new Color(.55f,.62f,.68f),.7f,.3f);

            torso=Part("NC Jacket Torso",PrimitiveType.Capsule,transform,new Vector3(0,1.12f,0),new Vector3(.54f,.68f,.34f),jacket).transform;
            Part("NC Shirt Front",PrimitiveType.Cube,torso,new Vector3(0,.12f,.48f),new Vector3(.43f,.62f,.08f),shirt);
            Part("NC Jacket Left Lapel",PrimitiveType.Cube,torso,new Vector3(-.13f,.24f,.535f),new Vector3(.10f,.43f,.055f),jacket).transform.localRotation=Quaternion.Euler(0,0,-18);
            Part("NC Jacket Right Lapel",PrimitiveType.Cube,torso,new Vector3(.13f,.24f,.535f),new Vector3(.10f,.43f,.055f),jacket).transform.localRotation=Quaternion.Euler(0,0,18);
            Part("NC Jacket Zipper",PrimitiveType.Cube,torso,new Vector3(0,-.08f,.535f),new Vector3(.025f,.47f,.025f),metal);
            var head=Part("NC Head",PrimitiveType.Sphere,transform,new Vector3(0,2.02f,0),new Vector3(.32f,.38f,.30f),skin);
            Part("NC Hair",PrimitiveType.Sphere,head.transform,new Vector3(0,.36f,-.02f),new Vector3(1.08f,.52f,1.08f),hair);
            Part("NC Hair Side",PrimitiveType.Sphere,head.transform,new Vector3(0,.08f,-.22f),new Vector3(1.02f,.62f,.65f),hair);
            foreach(float x in new[]{-.29f,.29f})
            {
                var eye=Part("NC Eye White",PrimitiveType.Sphere,head.transform,new Vector3(x,.08f,.42f),new Vector3(.20f,.16f,.08f),shirt);
                Part("NC Pupil",PrimitiveType.Sphere,eye.transform,new Vector3(0,0,.52f),new Vector3(.36f,.55f,.55f),hair);
                Part("NC Eyebrow",PrimitiveType.Cube,head.transform,new Vector3(x,.20f,.43f),new Vector3(.22f,.045f,.05f),hair);
            }
            Part("NC Nose",PrimitiveType.Sphere,head.transform,new Vector3(0,-.04f,.49f),new Vector3(.15f,.18f,.17f),skin);
            Part("NC Mouth",PrimitiveType.Cube,head.transform,new Vector3(0,-.22f,.43f),new Vector3(.18f,.035f,.025f),hair);

            leftArm=BuildLimb("NC Left Jacket Sleeve",new Vector3(-.39f,1.40f,0),jacket,skin,shoes);
            rightArm=BuildLimb("NC Right Jacket Sleeve",new Vector3(.39f,1.40f,0),jacket,skin,shoes);
            leftLeg=BuildLimb("NC Left Trouser",new Vector3(-.17f,.67f,0),pants,skin,shoes);
            rightLeg=BuildLimb("NC Right Trouser",new Vector3(.17f,.67f,0),pants,skin,shoes);
            torsoRest=torso.localPosition;
            leftArmRest=leftArm.localRotation;rightArmRest=rightArm.localRotation;
            leftLegRest=leftLeg.localRotation;rightLegRest=rightLeg.localRotation;
        }

        private Transform BuildLimb(string name,Vector3 position,Material fabric,Material skin,Material footwear)
        {
            var pivot=new GameObject(name+" Pivot").transform;
            pivot.SetParent(transform,false);pivot.localPosition=position;
            Part(name,PrimitiveType.Capsule,pivot,new Vector3(0,-.34f,0),new Vector3(.20f,.43f,.21f),fabric);
            if(name.Contains("Sleeve"))
                Part(name+" Hand",PrimitiveType.Sphere,pivot,new Vector3(0,-.72f,.01f),new Vector3(.19f,.18f,.18f),skin);
            else
                Part(name+" Shoe",PrimitiveType.Cube,pivot,new Vector3(0,-.60f,.14f),new Vector3(.30f,.15f,.46f),footwear);
            return pivot;
        }

        private static GameObject Part(string name,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=scale;
            var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=material;
            var collider=go.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            return go;
        }

        private static Material Mat(string name,Color color,float metallic,float roughness)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",1f-roughness);
            return material;
        }

        private void Start(){Build();}
        private void Update()
        {
            if(!built)Build();
            float speed=controller!=null?controller.velocity.magnitude:0f;
            float weight=Mathf.Clamp01(speed/2.2f);
            phase+=Time.deltaTime*Mathf.Lerp(1.5f,8f,weight);
            float swing=Mathf.Sin(phase)*32f*weight;
            if(leftArm!=null)leftArm.localRotation=leftArmRest*Quaternion.Euler(swing,0,0);
            if(rightArm!=null)rightArm.localRotation=rightArmRest*Quaternion.Euler(-swing,0,0);
            if(leftLeg!=null)leftLeg.localRotation=leftLegRest*Quaternion.Euler(-swing,0,0);
            if(rightLeg!=null)rightLeg.localRotation=rightLegRest*Quaternion.Euler(swing,0,0);
            if(torso!=null)torso.localPosition=torsoRest+Vector3.up*(Mathf.Abs(Mathf.Sin(phase*2f))*.025f*weight);
        }
    }
}