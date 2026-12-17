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
            if(player!=null)
            {
                if(player.GetComponent<PlayerCombatController>()==null)player.AddComponent<PlayerCombatController>();
                if(player.GetComponent<SimpleHealth>()==null)player.AddComponent<SimpleHealth>();
            }
            foreach(var enter in Object.FindObjectsOfType<VehicleEnterExitController>())
                if(enter.GetComponent<ArcadeVehicleDriveController>()==null)
                {
                    var body=enter.GetComponent<Rigidbody>();if(body==null)body=enter.gameObject.AddComponent<Rigidbody>();
                    body.mass=1350f;body.interpolation=RigidbodyInterpolation.Interpolate;
                    if(enter.GetComponent<ArcadeVehicleDriveController>()==null)enter.gameObject.AddComponent<ArcadeVehicleDriveController>();
                }
            var cinematic=new GameObject("NextCrime Opening Sequence");
            Object.DontDestroyOnLoad(cinematic);
            cinematic.AddComponent<NextCrimeOpeningSequence>();
        }
    }
}