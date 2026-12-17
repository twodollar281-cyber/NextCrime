using UnityEngine;
using NextCrime.World;

namespace NextCrime
{
    /// <summary>Scene bootstrap for the first visual slice. The capsule is a temporary placeholder.</summary>
    public sealed class NextCrimeWorldBootstrap : MonoBehaviour
    {
        [SerializeField] private bool createDistrictOnStart = true;
        [SerializeField] private Vector3 playerSpawn = new Vector3(0f,1.2f,-18f);

        private void Start()
        {
            if(createDistrictOnStart)
            {
                var district=new GameObject("NEXTCRIME | first urban district");
                district.AddComponent<NextCrimeCityBlock>();
            }
            CreatePrototypePlayer();
            ConfigureLighting();
        }

        private void CreatePrototypePlayer()
        {
            var player=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name="PLAYER PROTOTYPE | replace with original rigged model";
            player.transform.position=playerSpawn;
            player.transform.localScale=new Vector3(.82f,1f,.82f);
            var controller=player.AddComponent<CharacterController>();
            controller.height=1.9f;controller.radius=.38f;controller.center=new Vector3(0,.95f,0);
            player.AddComponent<PrototypeThirdPersonController>();

            var cameraObject=new GameObject("NextCrime third-person camera");
            var camera=cameraObject.AddComponent<Camera>();
            camera.fieldOfView=68f;camera.nearClipPlane=.08f;camera.farClipPlane=650f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<PrototypeFollowCamera>().SetTarget(player.transform);
        }

        private static void ConfigureLighting()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.43f,.55f,.68f);
            RenderSettings.ambientEquatorColor=new Color(.32f,.34f,.36f);
            RenderSettings.ambientGroundColor=new Color(.16f,.17f,.16f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.58f,.62f,.65f);
            RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=100;
            RenderSettings.fogEndDistance=420;
            var sunObject=new GameObject("NextCrime sun");
            var sun=sunObject.AddComponent<Light>();
            sun.type=LightType.Directional;sun.intensity=1.15f;sun.shadows=LightShadows.Soft;
            sun.transform.rotation=Quaternion.Euler(48,-32,0);
        }
    }
}