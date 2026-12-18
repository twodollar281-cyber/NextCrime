using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using NextCrime.Vehicles;
using NextCrime.Audio;
using NextCrime.Combat;
using NextCrime.Story;
using NextCrime.World;

namespace NextCrime.Presentation
{
    /// <summary>
    /// Runtime integration safety net. Authored city assets take priority; a bounded
    /// procedural district is created only when a build contains no city at all.
    /// </summary>
    public static class NextCrimePresentationBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Wire(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Wire(scene); }

        private static void Wire(Scene scene)
        {
            EnsureWorld(scene);

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) player = CreatePrototypePlayer();
            if (player != null)
            {
                EnsureCharacterController(player);
                if (player.GetComponent<PrototypeThirdPersonController>() == null)
                    player.AddComponent<PrototypeThirdPersonController>();

                var protagonistVisual = player.GetComponent<StoryProtagonistVisual>();
                if (protagonistVisual == null) protagonistVisual = player.AddComponent<StoryProtagonistVisual>();
                protagonistVisual.Build();

                if (player.GetComponent<PlayerCombatController>() == null)
                    player.AddComponent<PlayerCombatController>();
                if (player.GetComponent<SimpleHealth>() == null)
                    player.AddComponent<SimpleHealth>();

                var camera = Camera.main;
                if (camera == null)
                {
                    var cameraObject = new GameObject("NextCrime Main Camera");
                    cameraObject.tag = "MainCamera";
                    camera = cameraObject.AddComponent<Camera>();
                    camera.fieldOfView = 68f;
                    camera.nearClipPlane = 0.08f;
                    camera.farClipPlane = 850f;
                }

                if (camera.GetComponent<AudioListener>() == null)
                    camera.gameObject.AddComponent<AudioListener>();

                camera.allowHDR = true;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 850f);
                var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
                if(cameraData==null)cameraData=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing = true;
                cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                cameraData.antialiasingQuality = AntialiasingQuality.High;

                var follow = camera.GetComponent<PrototypeFollowCamera>();
                if (follow == null) follow = camera.gameObject.AddComponent<PrototypeFollowCamera>();
                follow.SetTarget(player.transform);
            }

            EnsureStorySystems();
            EnsureAndroidHud();

            foreach (var animator in Object.FindObjectsOfType<Animator>())
            {
                if (player != null && animator.transform.IsChildOf(player.transform)) continue;
                if (animator.GetComponentInParent<SimpleHealth>() == null)
                    animator.gameObject.AddComponent<SimpleHealth>();
            }

            foreach (var enter in Object.FindObjectsOfType<VehicleEnterExitController>())
                WireVehicle(enter);

            foreach (var item in Object.FindObjectsOfType<Transform>())
            {
                if (!item.name.ToLowerInvariant().Contains("nextcrime vehicle")) continue;
                var enter = item.GetComponent<VehicleEnterExitController>();
                if (enter == null) enter = item.gameObject.AddComponent<VehicleEnterExitController>();
                WireVehicle(enter);
            }

            if (Object.FindObjectOfType<NextCrimeOpeningSequence>() == null)
            {
                var cinematic = new GameObject("NextCrime Opening Sequence");
                Object.DontDestroyOnLoad(cinematic);
                cinematic.AddComponent<NextCrimeOpeningSequence>();
            }

            NextCrimeMainMenu.Ensure();
        }

        private static void EnsureWorld(Scene scene)
        {
            // The authored FBX is created by the Story APK workflow. Unity Cloud Build
            // targets may not run that asset-generation step, so never leave them empty.
            if (Object.FindObjectOfType<NextCrimeCityBlock>() != null) return;
            var authoredCity = GameObject.Find("NEXTCRIME | Open World City");
            if (authoredCity != null) return;

            var district = new GameObject("NEXTCRIME | Mobile Fallback District");
            SceneManager.MoveGameObjectToScene(district, scene);
            district.AddComponent<NextCrimeCityBlock>();
            foreach (var child in district.GetComponentsInChildren<Transform>(true))
                child.gameObject.isStatic = true;
            StaticBatchingUtility.Combine(district);
            Debug.LogWarning("[NextCrime] No imported city asset was found; using the lightweight fallback district.");
        }

        private static void EnsureCharacterController(GameObject player)
        {
            if (player.GetComponent<CharacterController>() != null) return;
            var capsule = player.GetComponent<CapsuleCollider>();
            if (capsule != null) Object.Destroy(capsule);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 0.95f, 0f);
        }

        private static void EnsureStorySystems()
        {
            if (Object.FindObjectOfType<StoryProtagonistSwitcher>() == null)
            {
                var leadManager = new GameObject("NextCrime Two Protagonist Manager");
                Object.DontDestroyOnLoad(leadManager);
                leadManager.AddComponent<StoryProtagonistSwitcher>();
            }

            if (StoryCampaignDirector.Instance == null &&
                Object.FindObjectOfType<StoryCampaignDirector>() == null)
            {
                var campaign = new GameObject("NextCrime Story Campaign Director");
                Object.DontDestroyOnLoad(campaign);
                campaign.AddComponent<StoryCampaignDirector>();
            }
        }

        private static void EnsureAndroidHud()
        {
            if (Object.FindObjectOfType<AndroidGameHUD>() != null) return;
            var hud = new GameObject("NextCrime Android HUD");
            Object.DontDestroyOnLoad(hud);
            hud.AddComponent<AndroidGameHUD>();
        }

        private static void WireVehicle(VehicleEnterExitController enter)
        {
            var root = enter.transform;
            var renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = new Bounds(Vector3.zero, new Vector3(2f, 1.5f, 4.5f));
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                for (int n = 1; n < renderers.Length; n++) bounds.Encapsulate(renderers[n].bounds);
            }

            if (root.GetComponent<NextCrimeVehicleAudio>() == null) root.gameObject.AddComponent<NextCrimeVehicleAudio>();
            var body = root.GetComponent<Rigidbody>();
            if (body == null) body = root.gameObject.AddComponent<Rigidbody>();
            bool bike = root.name.ToLowerInvariant().Contains("bike") ||
                        root.name.ToLowerInvariant().Contains("motorcycle");
            body.mass = bike ? 240f : 1350f;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            if (root.GetComponent<Collider>() == null)
            {
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = root.InverseTransformPoint(bounds.center);
                Vector3 size = root.InverseTransformVector(bounds.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }

            Transform door = null;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.ToUpperInvariant().Contains("DOOR_HINGE") &&
                    child.name.ToLowerInvariant().Contains("left"))
                {
                    door = child;
                    break;
                }
            }

            Vector3 center = root.InverseTransformPoint(bounds.center);
            Vector3 sizeLocal = root.InverseTransformVector(bounds.size);
            float halfLength = Mathf.Max(1.5f, Mathf.Abs(sizeLocal.x) * 0.5f);
            float halfWidth = Mathf.Max(0.55f, Mathf.Abs(sizeLocal.z) * 0.5f);
            float seatSide = bike ? 0f : -halfWidth * 0.43f;
            Vector3 seatPosition = new Vector3(halfLength * 0.18f, Mathf.Clamp(center.y, 1.15f, 1.6f), seatSide);
            Transform seat = FindOrCreate(root, "NC_DRIVER_SEAT", seatPosition);
            Transform exit = FindOrCreate(root, "NC_EXIT_POINT",
                seat.localPosition + new Vector3(0f, -1.1f, -halfWidth * 1.55f));
            Transform camera = FindOrCreate(root, "NC_SEATED_CAMERA",
                seat.localPosition + new Vector3(-1.1f, 0.72f, 0f));

            // Blender vehicle nose is local +X; the seated character and camera
            // face +X while the exit point sits beside the driver-side door.
            Quaternion driverFacing = Quaternion.LookRotation(Vector3.right, Vector3.up);
            seat.localRotation = driverFacing;
            exit.localRotation = driverFacing;
            camera.localRotation = driverFacing;
            if (!enter.HasSeatSetup) enter.Configure(door, seat, exit, camera);
            if (root.GetComponent<ArcadeVehicleDriveController>() == null)
                root.gameObject.AddComponent<ArcadeVehicleDriveController>();
            if (root.GetComponent<VehicleDamageController>() == null)
                root.gameObject.AddComponent<VehicleDamageController>();
        }

        private static Transform FindOrCreate(Transform parent, string name, Vector3 localPosition)
        {
            var found = parent.Find(name);
            if (found != null) return found;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        private static GameObject CreatePrototypePlayer()
        {
            var prefab=Resources.Load<GameObject>("Characters/nextcrime-rafi");
            GameObject player;
            if(prefab!=null)
            {
                player=Object.Instantiate(prefab,new Vector3(0f,1.2f,-18f),Quaternion.identity);
            }
            else
            {
                player=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                var capsule=player.GetComponent<CapsuleCollider>();
                if(capsule!=null)Object.Destroy(capsule);
            }
            player.name="RAFI | PLAYER";
            player.tag="Player";
            player.transform.position=new Vector3(0f,1.2f,-18f);
            var controller=player.GetComponent<CharacterController>();
            if(controller==null)controller=player.AddComponent<CharacterController>();
            controller.height=1.9f;
            controller.radius=.38f;
            controller.center=new Vector3(0f,.95f,0f);
            if(player.GetComponent<PrototypeThirdPersonController>()==null)player.AddComponent<PrototypeThirdPersonController>();
            if(player.GetComponent<PlayerCombatController>()==null)player.AddComponent<PlayerCombatController>();
            if(player.GetComponent<SimpleHealth>()==null)player.AddComponent<SimpleHealth>();
            var visual=player.GetComponent<StoryProtagonistVisual>();
            if(visual==null)visual=player.AddComponent<StoryProtagonistVisual>();
            visual.Build();
            return player;
        }
    }
}