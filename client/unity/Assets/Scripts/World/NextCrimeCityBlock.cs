using System;
using UnityEngine;

namespace NextCrime.World
{
    /// <summary>Deterministic non-voxel urban district prototype. Replace greybox pieces with authored assets.</summary>
    public sealed class NextCrimeCityBlock : MonoBehaviour
    {
        [SerializeField] private int seed = 281;
        [SerializeField, Min(1)] private int blocksPerSide = 3;
        [SerializeField, Min(35f)] private float blockSize = 54f;
        [SerializeField, Min(8f)] private float roadWidth = 13f;
        [SerializeField, Range(2, 8)] private int windowsPerFacade = 4;
        [SerializeField, Range(1, 4)] private int floorsMin = 2;
        [SerializeField, Range(2, 9)] private int floorsMax = 6;

        private Material asphalt, pavement, facadeWarm, facadeCool, glass, roof, lanePaint, foliage, bark, metal;
        private System.Random random;

        private void Awake()
        {
            random = new System.Random(seed);
            CreateMaterials();
            GenerateDistrict();
        }

        private static Material MakeMaterial(string materialName, Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = materialName, color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        private void CreateMaterials()
        {
            asphalt = MakeMaterial("Road | charcoal asphalt", new Color(.105f,.12f,.14f), .08f);
            pavement = MakeMaterial("Sidewalk | warm stone", new Color(.48f,.46f,.41f), .12f);
            facadeWarm = MakeMaterial("Facade | limestone", new Color(.68f,.57f,.43f), .08f);
            facadeCool = MakeMaterial("Facade | slate", new Color(.34f,.43f,.48f), .12f);
            glass = MakeMaterial("Windows | smoked glass", new Color(.075f,.16f,.2f), .72f);
            roof = MakeMaterial("Roof | dark metal", new Color(.16f,.18f,.2f), .35f);
            lanePaint = MakeMaterial("Road markings", new Color(.82f,.78f,.62f), .05f);
            foliage = MakeMaterial("Trees | deep green", new Color(.12f,.28f,.19f), .02f);
            bark = MakeMaterial("Trees | bark", new Color(.25f,.16f,.1f), .02f);
            metal = MakeMaterial("Street furniture | graphite", new Color(.12f,.14f,.16f), .55f);
        }

        private void GenerateDistrict()
        {
            float size = blocksPerSide * blockSize + (blocksPerSide + 1) * roadWidth;
            float origin = -size * .5f;
            CreateBox("District ground", new Vector3(0,-.65f,0), new Vector3(size+80,1,size+80), foliage);

            for (int i=0;i<=blocksPerSide;i++)
            {
                float c = origin + roadWidth*.5f + i*(blockSize+roadWidth);
                CreateBox("East-west avenue", new Vector3(0,-.12f,c), new Vector3(size,.22f,roadWidth), asphalt);
                CreateBox("North-south avenue", new Vector3(c,-.12f,0), new Vector3(roadWidth,.22f,size), asphalt);
                CreateLaneMarkings(c,size,true);
                CreateLaneMarkings(c,size,false);
            }

            for (int x=0;x<blocksPerSide;x++)
            for (int z=0;z<blocksPerSide;z++)
            {
                float cx=origin+roadWidth+x*(blockSize+roadWidth)+blockSize*.5f;
                float cz=origin+roadWidth+z*(blockSize+roadWidth)+blockSize*.5f;
                GenerateBlock(cx,cz);
            }
            CreateStreetLighting(origin,size);
        }

        private void GenerateBlock(float cx,float cz)
        {
            CreateBox("Stone sidewalk",new Vector3(cx,.02f,cz),
                new Vector3(blockSize+6, .35f, blockSize+6),pavement);
            int count=random.Next(2,5);
            for(int i=0;i<count;i++)
            {
                float width=Mathf.Lerp(12,22,(float)random.NextDouble());
                float depth=Mathf.Lerp(12,21,(float)random.NextDouble());
                float x=cx+Mathf.Lerp(-blockSize*.28f,blockSize*.28f,(float)random.NextDouble());
                float z=cz+Mathf.Lerp(-blockSize*.28f,blockSize*.28f,(float)random.NextDouble());
                int floors=random.Next(floorsMin,floorsMax+1);
                CreateBuilding(new Vector3(x,.2f,z),width,depth,floors*3.25f,
                    random.Next(0,2)==0?facadeWarm:facadeCool,floors);
            }
            float edge=blockSize*.5f-2.5f;
            for(int i=0;i<4;i++)
                CreateTree(new Vector3(cx+(i%2==0?-edge:edge),.2f,cz+(i<2?-edge:edge)));
        }

        private void CreateBuilding(Vector3 position,float width,float depth,float height,Material wall,int floors)
        {
            var root=new GameObject("Building | chamfered facade and pitched roof");
            root.transform.SetParent(transform,false);
            root.transform.position=position;

            float cut=Mathf.Min(width,depth)*.12f;
            Vector3[] p={
                new Vector3(-width/2+cut,0,-depth/2),new Vector3(width/2-cut,0,-depth/2),
                new Vector3(width/2,0,-depth/2+cut),new Vector3(width/2,0,depth/2-cut),
                new Vector3(width/2-cut,0,depth/2),new Vector3(-width/2+cut,0,depth/2),
                new Vector3(-width/2,0,depth/2-cut),new Vector3(-width/2,0,-depth/2+cut)};
            var vertices=new Vector3[24];
            for(int i=0;i<8;i++){vertices[i]=p[i];vertices[i+8]=p[i]+Vector3.up*height;vertices[i+16]=p[i]+Vector3.up*(height+1.6f);}
            var triangles=new int[8*6+8*3];
            int t=0;
            for(int i=0;i<8;i++)
            {
                int n=(i+1)%8;
                triangles[t++]=i;triangles[t++]=i+8;triangles[t++]=n+8;
                triangles[t++]=i;triangles[t++]=n+8;triangles[t++]=n;
                triangles[t++]=i+8;triangles[t++]=i+16;triangles[t++]=n+16;
            }
            var mesh=new Mesh{name="Chamfered architectural shell"};
            mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
            var shell=new GameObject("Generated building mesh");
            shell.transform.SetParent(root.transform,false);
            shell.AddComponent<MeshFilter>().sharedMesh=mesh;
            shell.AddComponent<MeshRenderer>().sharedMaterial=wall;
            shell.AddComponent<MeshCollider>().sharedMesh=mesh;

            CreateWindows(root.transform,width,depth,floors);
            CreateBoxChild(root.transform,"Roof ridge",new Vector3(0,height+1.25f,0),
                new Vector3(width*.72f,.32f,.7f),roof);
            CreateBoxChild(root.transform,"Entry canopy",new Vector3(0,2.1f,-depth*.5f-.35f),
                new Vector3(width*.36f,.22f,1),roof);
        }

        private void CreateWindows(Transform parent,float width,float depth,int floors)
        {
            for(int floor=0;floor<floors;floor++)
            for(int col=0;col<windowsPerFacade;col++)
            {
                float y=1.15f+floor*3.25f;
                float x=Mathf.Lerp(-width*.36f,width*.36f,(col+.5f)/windowsPerFacade);
                float z=Mathf.Lerp(-depth*.34f,depth*.34f,(col+.5f)/windowsPerFacade);
                Vector2 frontSize=new Vector2(width/(windowsPerFacade+1)*.62f,1.45f);
                Vector2 sideSize=new Vector2(depth/(windowsPerFacade+1)*.62f,1.45f);
                CreateQuad(parent,"Front window",new Vector3(x,y,-depth*.501f),frontSize,Quaternion.identity,glass);
                CreateQuad(parent,"Rear window",new Vector3(x,y,depth*.501f),frontSize,Quaternion.Euler(0,180,0),glass);
                CreateQuad(parent,"Side window",new Vector3(width*.501f,y,z),sideSize,Quaternion.Euler(0,90,0),glass);
                CreateQuad(parent,"Side window",new Vector3(-width*.501f,y,z),sideSize,Quaternion.Euler(0,-90,0),glass);
            }
        }

        private void CreateTree(Vector3 pos)
        {
            var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name="Street tree trunk";trunk.transform.SetParent(transform,false);
            trunk.transform.position=pos+Vector3.up*2;trunk.transform.localScale=new Vector3(.38f,2,.38f);
            trunk.GetComponent<Renderer>().sharedMaterial=bark;
            var trunkCollider=trunk.GetComponent<Collider>();if(trunkCollider!=null)Destroy(trunkCollider);
            var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name="Tree canopy";crown.transform.SetParent(transform,false);
            crown.transform.position=pos+Vector3.up*4.5f;crown.transform.localScale=new Vector3(3.2f,3.8f,3.2f);
            crown.GetComponent<Renderer>().sharedMaterial=foliage;
            var crownCollider=crown.GetComponent<Collider>();if(crownCollider!=null)Destroy(crownCollider);
        }

        private void CreateStreetLighting(float origin,float size)
        {
            for(float x=origin;x<=-origin;x+=27f)
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 pos=new Vector3(x,.2f,side*8f);
                var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name="Street light pole";pole.transform.SetParent(transform,false);
                pole.transform.position=pos+Vector3.up*3.2f;pole.transform.localScale=new Vector3(.12f,3.2f,.12f);
                pole.GetComponent<Renderer>().sharedMaterial=metal;
                var poleCollider=pole.GetComponent<Collider>();if(poleCollider!=null)Destroy(poleCollider);
                CreateBox("Street light arm",pos+new Vector3(0,6.2f,-side*.65f),new Vector3(1.4f,.12f,.12f),metal,false);
            }
        }

        private void CreateLaneMarkings(float coordinate,float length,bool horizontal)
        {
            for(float offset=-length*.5f+5;offset<length*.5f;offset+=10)
            {
                Vector3 pos=horizontal?new Vector3(offset,.005f,coordinate):new Vector3(coordinate,.005f,offset);
                Vector3 scale=horizontal?new Vector3(4,.025f,.16f):new Vector3(.16f,.025f,4);
                CreateBox("Broken lane marking",pos,scale,lanePaint,false);
            }
        }

        private void CreateBox(string name,Vector3 position,Vector3 scale,Material material,bool collision=true)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name=name;item.transform.SetParent(transform,false);item.transform.position=position;
            item.transform.localScale=scale;item.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision){var collider=item.GetComponent<Collider>();if(collider!=null)Destroy(collider);}
        }

        private static void CreateBoxChild(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name=name;item.transform.SetParent(parent,false);item.transform.localPosition=position;
            item.transform.localScale=scale;item.GetComponent<Renderer>().sharedMaterial=material;
            var collider=item.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        }

        private static void CreateQuad(Transform parent,string name,Vector3 position,Vector2 size,Quaternion rotation,Material material)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Quad);
            item.name=name;item.transform.SetParent(parent,false);item.transform.localPosition=position;
            item.transform.localRotation=rotation;item.transform.localScale=new Vector3(size.x,size.y,1);
            item.GetComponent<Renderer>().sharedMaterial=material;
            var collider=item.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        }
    }
}