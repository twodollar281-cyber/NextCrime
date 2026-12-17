using UnityEngine;
using UnityEngine.SceneManagement;
using NextCrime.Vehicles;
using NextCrime.Combat;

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
            foreach(var enter in Object.FindObjectsOfType<VehicleEnterExitController>())
                if(enter.GetComponent<ArcadeVehicleDriveController>()==null)
                {
                    var body=enter.GetComponent<Rigidbody>();if(body==null)body=enter.gameObject.AddComponent<Rigidbody>();
                    body.mass=1350f;body.interpolation=RigidbodyInterpolation.Interpolate;
                    var mesh=enter.GetComponent<MeshCollider>();
                    if(mesh!=null)mesh.convex=true;
                    if(enter.GetComponent<Collider>()==null)enter.gameObject.AddComponent<BoxCollider>();
                    enter.gameObject.AddComponent<ArcadeVehicleDriveController>();
                }
            if(Object.FindObjectOfType<NextCrimeOpeningSequence>()==null)
            {
                var cinematic=new GameObject("NextCrime Opening Sequence");
                Object.DontDestroyOnLoad(cinematic);
                cinematic.AddComponent<NextCrimeOpeningSequence>();
            }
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