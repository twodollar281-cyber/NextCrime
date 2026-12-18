using UnityEngine;
using UnityEngine.SceneManagement;
using NextCrime.Vehicles;
using NextCrime.Combat;
using NextCrime.Story;

namespace NextCrime.Presentation
{
    /// <summary>Wires the prototype gameplay systems into scene objects without Inspector hand-wiring.</summary>
    public static class NextCrimePresentationBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded-=OnSceneLoaded;SceneManager.sceneLoaded+=OnSceneLoaded;
            Wire(SceneManager.GetActiveScene());
        }
        private static void OnSceneLoaded(Scene scene,LoadSceneMode mode){Wire(scene);}
        private static void Wire(Scene scene)
        {
            var player=GameObject.FindGameObjectWithTag("Player");
            if(player==null) player=CreatePrototypePlayer();
            if(player!=null)
            {
                var protagonistVisual=player.GetComponent<StoryProtagonistVisual>();
                if(protagonistVisual==null)protagonistVisual=player.AddComponent<StoryProtagonistVisual>();
                protagonistVisual.Build();
                if(player.GetComponent<PlayerCombatController>()==null)player.AddComponent<PlayerCombatController>();
                if(player.GetComponent<SimpleHealth>()==null)player.AddComponent<SimpleHealth>();
                var follow=Object.FindObjectOfType<PrototypeFollowCamera>();
                if(Camera.main==null)
                {
                    var cameraObject=new GameObject("NextCrime Main Camera");cameraObject.tag="MainCamera";
                    var camera=cameraObject.AddComponent<Camera>();camera.fieldOfView=68;camera.farClipPlane=650;
                    cameraObject.AddComponent<AudioListener>();follow=cameraObject.AddComponent<PrototypeFollowCamera>();
                }
                if(follow!=null)follow.SetTarget(player.transform);
            }
            if (Object.FindObjectOfType<StoryProtagonistSwitcher>() == null)
            {
                var leadManager = new GameObject("NextCrime Two Protagonist Manager");
                Object.DontDestroyOnLoad(leadManager);
                leadManager.AddComponent<StoryProtagonistSwitcher>();
            }
            foreach(var animator in Object.FindObjectsOfType<Animator>())
            {
                if(player!=null && animator.transform.IsChildOf(player.transform))continue;
                if(animator.GetComponentInParent<SimpleHealth>()==null)animator.gameObject.AddComponent<SimpleHealth>();
            }
            foreach(var enter in Object.FindObjectsOfType<VehicleEnterExitController>()) WireVehicle(enter);
            foreach(var item in Object.FindObjectsOfType<Transform>())
            {
                string n=item.name.ToLowerInvariant();
                if(n.Contains("nextcrime vehicle"))
                {
                    var enter=item.GetComponent<VehicleEnterExitController>();if(enter==null)enter=item.gameObject.AddComponent<VehicleEnterExitController>();
                    WireVehicle(enter);
                }
            }
            if(Object.FindObjectOfType<NextCrimeOpeningSequence>()==null)
            {
                var cinematic=new GameObject("NextCrime Opening Sequence");
                Object.DontDestroyOnLoad(cinematic);
                cinematic.AddComponent<NextCrimeOpeningSequence>();
            }
            NextCrimeMainMenu.Ensure();
        }
        private static void WireVehicle(VehicleEnterExitController enter)
        {
            var root=enter.transform;
            var renderers=root.GetComponentsInChildren<Renderer>();
            Bounds bounds=new Bounds(Vector3.zero,new Vector3(2f,1.5f,4.5f));
            if(renderers.Length>0){bounds=renderers[0].bounds;for(int n=1;n<renderers.Length;n++)bounds.Encapsulate(renderers[n].bounds);}
            var body=root.GetComponent<Rigidbody>();if(body==null)body=root.gameObject.AddComponent<Rigidbody>();
            bool bike=root.name.ToLowerInvariant().Contains("bike")||root.name.ToLowerInvariant().Contains("motorcycle");
            body.mass=bike?240f:1350f;body.interpolation=RigidbodyInterpolation.Interpolate;
            var rootCollider=root.GetComponent<Collider>();
            if(rootCollider==null)
            {
                var box=root.gameObject.AddComponent<BoxCollider>();
                box.center=root.InverseTransformPoint(bounds.center);
                Vector3 size=root.InverseTransformVector(bounds.size);box.size=new Vector3(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));
            }
            Transform door=null;
            foreach(var child in root.GetComponentsInChildren<Transform>(true))
                if(child.name.ToUpperInvariant().Contains("DOOR_HINGE")&&child.name.ToLowerInvariant().Contains("left")){door=child;break;}
            Vector3 center=root.InverseTransformPoint(bounds.center);
            Vector3 sizeLocal=root.InverseTransformVector(bounds.size);
            float halfWidth=Mathf.Max(.55f,Mathf.Abs(sizeLocal.x)*.5f);
            Transform seat=FindOrCreate(root,"NC_DRIVER_SEAT",center+new Vector3(-halfWidth*.35f,-Mathf.Max(.15f,sizeLocal.y*.18f),bike?0f:.15f));
            Transform exit=FindOrCreate(root,"NC_EXIT_POINT",seat.localPosition+new Vector3(-halfWidth*1.25f,-.55f,0f));
            Transform camera=FindOrCreate(root,"NC_SEATED_CAMERA",seat.localPosition+new Vector3(0,.62f,.35f));
            if(!enter.HasSeatSetup)enter.Configure(door,seat,exit,camera);
            if(root.GetComponent<ArcadeVehicleDriveController>()==null)root.gameObject.AddComponent<ArcadeVehicleDriveController>();
            if(root.GetComponent<VehicleDamageController>()==null)root.gameObject.AddComponent<VehicleDamageController>();
        }
        private static Transform FindOrCreate(Transform parent,string name,Vector3 localPosition)
        {
            var found=parent.Find(name);if(found!=null)return found;
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=localPosition;go.transform.localRotation=Quaternion.identity;return go.transform;
        }
        private static GameObject CreatePrototypePlayer()
        {
            var player=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name="NextCrime Player";player.tag="Player";player.transform.position=new Vector3(0,1.2f,-18f);
            var capsule=player.GetComponent<CapsuleCollider>();if(capsule!=null)Object.Destroy(capsule);
            var controller=player.AddComponent<CharacterController>();controller.height=1.9f;controller.radius=.38f;controller.center=new Vector3(0,.95f,0);
            player.AddComponent<PrototypeThirdPersonController>();player.AddComponent<PlayerCombatController>();player.AddComponent<SimpleHealth>();
            var cameraObject=new GameObject("NextCrime Main Camera");cameraObject.tag="MainCamera";
            var camera=cameraObject.AddComponent<Camera>();camera.fieldOfView=68;camera.nearClipPlane=.08f;camera.farClipPlane=650;
            cameraObject.AddComponent<AudioListener>();cameraObject.AddComponent<PrototypeFollowCamera>().SetTarget(player.transform);
            return player;
        }
    }
}