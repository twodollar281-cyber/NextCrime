using UnityEngine;
using NextCrime.World;

namespace NextCrime
{
    /// <summary>Scene bootstrap for the first visual slice. The capsule is a temporary placeholder.</summary>
    public sealed class NextCrimeWorldBootstrap : MonoBehaviour
    {
        [Header("Optional greybox tools — disabled for the art-first scene")]
        [SerializeField] private bool createDistrictOnStart = false;
        [SerializeField] private bool createPrototypePlayerOnStart = false;
        [SerializeField] private bool configurePrototypeLighting = true;
        [SerializeField] private Vector3 playerSpawn = new Vector3(0f, 1.2f, -18f);

        private void Start()
        {
            if (createDistrictOnStart)
            {
                var district = new GameObject("NEXTCRIME | first urban district");
                district.AddComponent<NextCrimeCityBlock>();
            }

            if (createPrototypePlayerOnStart)
                CreatePrototypePlayer();

            if (configurePrototypeLighting)
                ConfigureLighting();
        }

        private void CreatePrototypePlayer()
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "PLAYER PROTOTYPE | replace with original rigged model";
            player.transform.position = playerSpawn;
            player.transform.localScale = new Vector3(0.82f, 1f, 0.82f);

            // CharacterController owns movement collision; remove the primitive's duplicate collider.
            var primitiveCollider = player.GetComponent<CapsuleCollider>();
            if (primitiveCollider != null) Destroy(primitiveCollider);

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 0.95f, 0f);
            player.AddComponent<PrototypeThirdPersonController>();

            var cameraObject = new GameObject("NextCrime third-person camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 68f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 650f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<PrototypeFollowCamera>().SetTarget(player.transform);
        }

        private static void ConfigureLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.43f, 0.55f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.34f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.17f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.58f, 0.62f, 0.65f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 100f;
            RenderSettings.fogEndDistance = 420f;

            var sunObject = new GameObject("NextCrime sun");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }
    }
}