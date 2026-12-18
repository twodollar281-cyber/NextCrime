using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using NextCrime.Story;
using NextCrime.Vehicles;
using NextCrime.Audio;

namespace NextCrime.Editor
{
    /// <summary>Creates the Story Mode scene from generated city/vehicle assets and builds an Android APK.</summary>
    public static class NextCrimeStoryBuild
    {
        private const string CityPath="Assets/Art/Environment/Generated/nextcrime-city-assets.fbx";
        private const string ScenePath="Assets/Scenes/NextCrime_Story.unity";
        private const string OutputPath="Build/NextCrime-Story.apk";
        private const string VehicleFolder="Assets/Art/Vehicles/Generated";
        public static bool ScenePreparedForCurrentEditorSession { get; private set; }
        public static bool MinimalDiagnosticBuildActive { get; private set; }

        [MenuItem("NextCrime/Story Mode/Build Story Scene")]
        public static void BuildStoryScene()
        {
            AssetDatabase.Refresh();
            var cityAsset=AssetDatabase.LoadAssetAtPath<GameObject>(CityPath);
            if(cityAsset==null)throw new Exception("Generated city FBX missing: "+CityPath);

            Directory.CreateDirectory("Assets/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var city=PrefabUtility.InstantiatePrefab(cityAsset,scene) as GameObject;
            if(city==null)city=UnityEngine.Object.Instantiate(cityAsset);
            city.name="NEXTCRIME | Open World City";
            city.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            city.transform.localScale=Vector3.one;

            var world=new GameObject("NEXTCRIME | Story World Systems");
            var worldBootstrap=world.AddComponent<NextCrimeWorldBootstrap>();
            var serialized=new SerializedObject(worldBootstrap);
            serialized.FindProperty("createDistrictOnStart").boolValue=false;
            serialized.FindProperty("createPrototypePlayerOnStart").boolValue=false;
            serialized.FindProperty("configurePrototypeLighting").boolValue=false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            ConfigureLighting();
            BakeNavigation(city);
            BuildPlayer(world.transform);
            BuildObjectiveMarkers(world.transform);
            BuildStoryContacts(world.transform);
            BuildAmbientPedestrians(world.transform);
            BuildTraffic(world.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,ScenePath);
            ScenePreparedForCurrentEditorSession=true;
            var scenes=new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(x=>x.path==ScenePath);
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int trafficCount=world.GetComponentsInChildren<VehicleEnterExitController>(true).Length;
            int pedestrianCount=world.GetComponentsInChildren<AmbientPedestrianAI>(true).Length;
            int playableControllers=world.GetComponentsInChildren<PrototypeThirdPersonController>(true).Length;
            var player=GameObject.FindGameObjectWithTag("Player");
            if(trafficCount!=8)throw new Exception("Story scene traffic validation failed. Expected 8 vehicles, found "+trafficCount);
            if(pedestrianCount<19)throw new Exception("Story scene pedestrian validation failed. Expected at least 19 pedestrians, found "+pedestrianCount);
            if(player==null||playableControllers!=1)throw new Exception("Story scene player validation failed. A single tagged player with a movement controller is required.");
            if(Camera.main==null||Camera.main.GetComponent<PrototypeFollowCamera>()==null)
                throw new Exception("Story scene camera validation failed. A tagged follow camera is required.");
            Debug.Log("NEXTCRIME_STORY_SCENE_READY chapters=30 contacts=5 player=1 camera=1 traffic="+trafficCount+" pedestrians="+pedestrianCount+" navmesh=baked");
        }

        private static void ConfigureLighting()
        {
            var lightObject=new GameObject("NEXTCRIME | Golden Hour Sun");
            var sun=lightObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.color=new Color(1f,.82f,.66f);
            sun.intensity=1.35f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.86f;
            lightObject.transform.rotation=Quaternion.Euler(34f,-28f,0f);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.30f,.47f,.68f);
            RenderSettings.ambientEquatorColor=new Color(.39f,.39f,.40f);
            RenderSettings.ambientGroundColor=new Color(.13f,.14f,.17f);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.55f,.61f,.67f);
            RenderSettings.fogStartDistance=115f;
            RenderSettings.fogEndDistance=390f;
        }

        private static void BakeNavigation(GameObject city)
        {
            var surface=city.GetComponent<NavMeshSurface>();
            if(surface==null)surface=city.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.All;
            surface.useGeometry=NavMeshCollectGeometry.RenderMeshes;
            surface.layerMask=~0;
            surface.agentTypeID=0;
            surface.BuildNavMesh();
            if(surface.navMeshData==null)throw new Exception("NavMesh bake failed: city mesh has no walkable surface.");
        }

        private static Vector3 GroundPosition(Vector3 candidate)
        {
            if(NavMesh.SamplePosition(candidate,out NavMeshHit hit,18f,NavMesh.AllAreas))
                return hit.position;
            return candidate;
        }

        private static void BuildPlayer(Transform parent)
        {
            // The art-first scene disables the greybox bootstrap player, so the
            // authored Story scene must explicitly create its playable character and camera.
            Vector3 spawn = GroundPosition(new Vector3(0f, 0f, -18f)) + Vector3.up * 1.15f;
            var rafiAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/Characters/nextcrime-rafi.fbx");
            GameObject player = rafiAsset != null
                ? PrefabUtility.InstantiatePrefab(rafiAsset) as GameObject
                : null;
            if (player == null)
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.transform.localScale = new Vector3(.82f, 1f, .82f);
                var primitiveCollider = player.GetComponent<CapsuleCollider>();
                if (primitiveCollider != null) UnityEngine.Object.DestroyImmediate(primitiveCollider);
            }
            player.name = "RAFI | PLAYER";
            player.tag = "Player";
            player.transform.SetParent(parent, false);
            player.transform.SetPositionAndRotation(spawn, Quaternion.identity);

            var controller = player.GetComponent<CharacterController>();
            if (controller == null) controller = player.AddComponent<CharacterController>();
            controller.height = 1.9f;
            controller.radius = .38f;
            controller.center = new Vector3(0f, .95f, 0f);
            player.AddComponent<PrototypeThirdPersonController>();
            player.AddComponent<NextCrime.Combat.PlayerCombatController>();
            player.AddComponent<NextCrime.Combat.SimpleHealth>();
            player.AddComponent<StoryProtagonistVisual>();

            var cameraObject = new GameObject("NEXTCRIME | Third Person Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = spawn + new Vector3(0f, 3.3f, -6.5f);
            cameraObject.transform.rotation = Quaternion.LookRotation(
                spawn + Vector3.up * 1.45f - cameraObject.transform.position, Vector3.up);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 68f;
            camera.nearClipPlane = .08f;
            camera.farClipPlane = 650f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<PrototypeFollowCamera>().SetTarget(player.transform);

            parent.gameObject.AddComponent<StoryProtagonistSwitcher>();
            Debug.Log("NEXTCRIME_PLAYER_READY: player, combat, health, protagonist switcher and follow camera created.");
        }

        private static void BuildObjectiveMarkers(Transform parent)
        {
            var campaign=StoryCampaignContent.CreateCampaign();
            for(int i=0;i<campaign.Length;i++)
            {
                int count=campaign[i].requiredObjectives;
                for(int step=0;step<count;step++)
                {
                    float angle=(i*2.39996f+step*.8f);
                    float radius=18f+(i%6)*13f;
                    Vector3 pos=GroundPosition(new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));
                    string kind=campaign[i].objectiveKinds!=null&&step<campaign[i].objectiveKinds.Length
                        ? campaign[i].objectiveKinds[step] : "REACH";
                    if(kind=="ELIMINATE")
                    {
                        var guard=CreateHumanoid("Hostile Guard | "+campaign[i].id+" | "+(step+1),
                            pos,new Color(.34f,.075f,.065f),parent);
                        var agent=guard.AddComponent<NavMeshAgent>();
                        agent.speed=2.7f;agent.angularSpeed=360f;agent.acceleration=12f;
                        agent.radius=.34f;agent.height=1.8f;agent.stoppingDistance=1.35f;
                        guard.AddComponent<StoryMissionTarget>().Configure(campaign[i].id,step);
                        guard.AddComponent<StoryMissionGuardAI>();
                        continue;
                    }

                    var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    marker.name="STORY OBJECTIVE | "+campaign[i].id+" | "+(step+1)+" | "+kind;
                    marker.transform.SetParent(parent,false);
                    marker.transform.position=pos+Vector3.up*.08f;
                    marker.transform.localScale=new Vector3(1.6f,.07f,1.6f);
                    var renderer=marker.GetComponent<Renderer>();
                    Color objectiveColor=kind=="DEFEND"?new Color(1f,.38f,.12f):
                        (kind=="INTERACT"?new Color(.15f,.78f,.55f):new Color(.06f,.55f,1f));
                    renderer.sharedMaterial=CreateEmissionMaterial("NC Objective "+i+" "+kind,objectiveColor);
                    var collider=marker.GetComponent<Collider>();collider.isTrigger=true;
                    var trigger=marker.AddComponent<StoryObjectiveTrigger>();
                    trigger.Configure(campaign[i].id,step,1,kind);
                    if(step==0||step==3)
                    {
                        var checkpoint=marker.AddComponent<StoryCheckpointTrigger>();
                        checkpoint.Configure(i*2+(step==3?1:0),marker.transform,campaign[i].id,step);
                    }
                    if(kind=="DEFEND")
                    {
                        for(int guardIndex=0;guardIndex<2;guardIndex++)
                        {
                            Vector3 guardPosition=GroundPosition(pos+new Vector3(guardIndex==0?-5f:5f,0f,guardIndex==0?4f:-4f));
                            var guard=CreateHumanoid("Defend Guard | "+campaign[i].id+" | "+guardIndex,
                                guardPosition,new Color(.34f,.075f,.065f),parent);
                            var agent=guard.AddComponent<NavMeshAgent>();
                            agent.speed=2.5f;agent.angularSpeed=360f;agent.acceleration=11f;
                            agent.radius=.34f;agent.height=1.8f;agent.stoppingDistance=1.35f;
                            guard.AddComponent<StoryMissionTarget>().Configure(campaign[i].id,step,false);
                            guard.AddComponent<StoryMissionGuardAI>();
                        }
                    }
                }
            }

            var sideJobs=new[]{
                new {id="SIDE-LEYLA-01",position=new Vector3(-56,0,22)},
                new {id="SIDE-MURAD-01",position=new Vector3(52,0,-12)},
                new {id="SIDE-NIGAR-01",position=new Vector3(24,0,62)},
                new {id="SIDE-TURAL-01",position=new Vector3(-18,0,-64)},
                new {id="SIDE-FARID-01",position=new Vector3(68,0,48)}
            };
            foreach(var job in sideJobs)
            {
                var marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name="SIDE MISSION OBJECTIVE | "+job.id;
                marker.transform.SetParent(parent,false);
                marker.transform.position=GroundPosition(job.position)+Vector3.up*1.0f;
                marker.transform.localScale=Vector3.one*1.25f;
                marker.GetComponent<Renderer>().sharedMaterial=CreateEmissionMaterial("NC Side Mission "+job.id,new Color(1f,.62f,.12f));
                var trigger=marker.GetComponent<Collider>();trigger.isTrigger=true;
                marker.AddComponent<StorySideMissionObjective>().Configure(job.id);
            }
        }

        private static Material CreateEmissionMaterial(string name,Color color)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color*1.8f);
            }
            return material;
        }

        private static void BuildStoryContacts(Transform parent)
        {
            var entries=new[]{
                new {name="Leyla Mammadova",contact=StoryContactDialogue.Contact.Leyla,pos=new Vector3(-48,0,-24),color=new Color(.12f,.34f,.58f)},
                new {name="Murad Safarov",contact=StoryContactDialogue.Contact.Murad,pos=new Vector3(44,0,-38),color=new Color(.18f,.42f,.30f)},
                new {name="Nigar Hasanli",contact=StoryContactDialogue.Contact.Nigar,pos=new Vector3(62,0,28),color=new Color(.48f,.24f,.48f)},
                new {name="Tural Valiyev",contact=StoryContactDialogue.Contact.Tural,pos=new Vector3(-32,0,58),color=new Color(.32f,.34f,.38f)},
                new {name="Farid Gurbanov",contact=StoryContactDialogue.Contact.Farid,pos=new Vector3(18,0,72),color=new Color(.48f,.16f,.13f)}
            };
            foreach(var entry in entries)
            {
                Vector3 pos=GroundPosition(entry.pos);
                var npc=CreateHumanoid(entry.name,pos,entry.color,parent);
                var agent=npc.AddComponent<NavMeshAgent>();
                agent.speed=1.65f;agent.angularSpeed=300;agent.acceleration=7;agent.radius=.32f;agent.height=1.8f;agent.stoppingDistance=.65f;
                var brain=npc.AddComponent<AmbientPedestrianAI>();
                var contact=npc.AddComponent<StoryContactDialogue>();
                contact.Configure(entry.contact,entry.contact!=StoryContactDialogue.Contact.Farid);
            }
        }

        private static GameObject CreateHumanoid(string name,Vector3 position,Color clothing,Transform parent)
        {
            var root=new GameObject(name);
            root.transform.SetParent(parent,false);
            root.transform.position=position;
            var hitCollider=root.AddComponent<CapsuleCollider>();
            hitCollider.height=1.9f;hitCollider.radius=.32f;hitCollider.center=new Vector3(0,.95f,0);
            root.AddComponent<NextCrime.Combat.SimpleHealth>();
            var clothingMaterial=CreateEmissionMaterial(name+" | jacket",clothing);
            var pantsMaterial=CreateEmissionMaterial(name+" | trousers",Color.Lerp(clothing,new Color(.035f,.05f,.075f),.62f));
            var skinMaterial=CreateEmissionMaterial(name+" | skin",new Color(.64f,.48f,.37f));
            var hairMaterial=CreateEmissionMaterial(name+" | hair",new Color(.035f,.027f,.025f));
            var shirtMaterial=CreateEmissionMaterial(name+" | shirt",new Color(.78f,.79f,.76f));
            var shoeMaterial=CreateEmissionMaterial(name+" | shoes",new Color(.025f,.03f,.04f));
            var metalMaterial=CreateEmissionMaterial(name+" | accessories",new Color(.42f,.5f,.56f));
            var torso=CreateCharacterPart(name+" | jacket torso",PrimitiveType.Capsule,root.transform,new Vector3(0,1.12f,0),new Vector3(.43f,.62f,.30f),clothingMaterial);
            CreateCharacterPart(name+" | shirt front",PrimitiveType.Cube,torso.transform,new Vector3(0,.12f,.48f),new Vector3(.55f,.62f,.08f),shirtMaterial);
            CreateCharacterPart(name+" | jacket lapel left",PrimitiveType.Cube,torso.transform,new Vector3(-.16f,.22f,.54f),new Vector3(.12f,.48f,.055f),clothingMaterial).transform.localRotation=Quaternion.Euler(0,0,-16);
            CreateCharacterPart(name+" | jacket lapel right",PrimitiveType.Cube,torso.transform,new Vector3(.16f,.22f,.54f),new Vector3(.12f,.48f,.055f),clothingMaterial).transform.localRotation=Quaternion.Euler(0,0,16);
            CreateCharacterPart(name+" | jacket zipper",PrimitiveType.Cube,torso.transform,new Vector3(0,-.08f,.55f),new Vector3(.035f,.45f,.025f),metalMaterial);
            var head=CreateCharacterPart(name+" | head",PrimitiveType.Sphere,root.transform,new Vector3(0,1.93f,0),new Vector3(.27f,.31f,.27f),skinMaterial);
            CreateCharacterPart(name+" | hair",PrimitiveType.Sphere,head.transform,new Vector3(0,.36f,-.02f),new Vector3(1.08f,.52f,1.08f),hairMaterial);
            CreateCharacterPart(name+" | hair back",PrimitiveType.Sphere,head.transform,new Vector3(0,.04f,-.30f),new Vector3(1.0f,.70f,.58f),hairMaterial);
            foreach(float eyeX in new[]{-.29f,.29f})
            {
                var eye=CreateCharacterPart(name+" | eye",PrimitiveType.Sphere,head.transform,new Vector3(eyeX,.08f,.43f),new Vector3(.19f,.16f,.08f),shirtMaterial);
                CreateCharacterPart(name+" | pupil",PrimitiveType.Sphere,eye.transform,new Vector3(0,0,.52f),new Vector3(.38f,.52f,.52f),hairMaterial);
                CreateCharacterPart(name+" | eyebrow",PrimitiveType.Cube,head.transform,new Vector3(eyeX,.20f,.44f),new Vector3(.22f,.045f,.045f),hairMaterial);
            }
            CreateCharacterPart(name+" | nose",PrimitiveType.Sphere,head.transform,new Vector3(0,-.045f,.49f),new Vector3(.16f,.18f,.16f),skinMaterial);
            CreateCharacterPart(name+" | mouth",PrimitiveType.Cube,head.transform,new Vector3(0,-.22f,.44f),new Vector3(.18f,.035f,.025f),hairMaterial);
            var leftArm=CreateCharacterPart(name+" | left sleeve",PrimitiveType.Capsule,root.transform,new Vector3(-.43f,1.12f,0),new Vector3(.17f,.47f,.17f),clothingMaterial);
            var rightArm=CreateCharacterPart(name+" | right sleeve",PrimitiveType.Capsule,root.transform,new Vector3(.43f,1.12f,0),new Vector3(.17f,.47f,.17f),clothingMaterial);
            leftArm.transform.localRotation=Quaternion.Euler(0,0,-8f);
            rightArm.transform.localRotation=Quaternion.Euler(0,0,8f);
            CreateCharacterPart(name+" | left hand",PrimitiveType.Sphere,leftArm.transform,new Vector3(0,-.88f,.02f),new Vector3(.35f,.34f,.35f),skinMaterial);
            CreateCharacterPart(name+" | right hand",PrimitiveType.Sphere,rightArm.transform,new Vector3(0,-.88f,.02f),new Vector3(.35f,.34f,.35f),skinMaterial);
            var leftLeg=CreateCharacterPart(name+" | left trouser",PrimitiveType.Capsule,root.transform,new Vector3(-.17f,.46f,0),new Vector3(.20f,.48f,.20f),pantsMaterial);
            var rightLeg=CreateCharacterPart(name+" | right trouser",PrimitiveType.Capsule,root.transform,new Vector3(.17f,.46f,0),new Vector3(.20f,.48f,.20f),pantsMaterial);
            CreateCharacterPart(name+" | left shoe",PrimitiveType.Cube,leftLeg.transform,new Vector3(0,-.70f,.14f),new Vector3(1.4f,.35f,2.2f),shoeMaterial);
            CreateCharacterPart(name+" | right shoe",PrimitiveType.Cube,rightLeg.transform,new Vector3(0,-.70f,.14f),new Vector3(1.4f,.35f,2.2f),shoeMaterial);
            var gait=root.AddComponent<ProceduralPedestrianAnimation>();
            gait.Configure(torso.transform,leftArm.transform,rightArm.transform,leftLeg.transform,rightLeg.transform,head.transform);
            return root;
        }

        private static void PoseSeatedDriver(Transform root)
        {
            if(root==null)return;
            var torso=root.Find(root.name+" | jacket torso");
            var head=root.Find(root.name+" | head");
            var leftArm=root.Find(root.name+" | left sleeve");
            var rightArm=root.Find(root.name+" | right sleeve");
            var leftLeg=root.Find(root.name+" | left trouser");
            var rightLeg=root.Find(root.name+" | right trouser");
            var leftShoe=root.Find(root.name+" | left trouser/"+root.name+" | left shoe");
            var rightShoe=root.Find(root.name+" | right trouser/"+root.name+" | right shoe");
            if(torso!=null){torso.localPosition=new Vector3(0f,.22f,0f);torso.localScale=new Vector3(.43f,.48f,.30f);}
            if(head!=null)head.localPosition=new Vector3(0f,.88f,0f);
            if(leftArm!=null){leftArm.localPosition=new Vector3(-.24f,.55f,-.02f);leftArm.localScale=new Vector3(.14f,.28f,.14f);leftArm.localRotation=Quaternion.Euler(-90f,0f,-10f);}
            if(rightArm!=null){rightArm.localPosition=new Vector3(.24f,.55f,-.02f);rightArm.localScale=new Vector3(.14f,.28f,.14f);rightArm.localRotation=Quaternion.Euler(-90f,0f,10f);}
            if(leftLeg!=null){leftLeg.localPosition=new Vector3(-.16f,-.22f,.18f);leftLeg.localScale=new Vector3(.17f,.30f,.17f);leftLeg.localRotation=Quaternion.Euler(90f,0f,0f);}
            if(rightLeg!=null){rightLeg.localPosition=new Vector3(.16f,-.22f,.18f);rightLeg.localScale=new Vector3(.17f,.30f,.17f);rightLeg.localRotation=Quaternion.Euler(90f,0f,0f);}
            if(leftShoe!=null)leftShoe.localPosition=new Vector3(0f,.50f,.12f);
            if(rightShoe!=null)rightShoe.localPosition=new Vector3(0f,.50f,.12f);
        }

        private static GameObject CreateCharacterPart(string name,PrimitiveType type,Transform parent,Vector3 localPosition,Vector3 localScale,Material material)
        {
            var part=GameObject.CreatePrimitive(type);
            part.name=name;
            part.transform.SetParent(parent,false);
            part.transform.localPosition=localPosition;
            part.transform.localScale=localScale;
            part.GetComponent<Renderer>().sharedMaterial=material;
            var collider=part.GetComponent<Collider>();
            if(collider!=null)UnityEngine.Object.DestroyImmediate(collider);
            return part;
        }

        private static void BuildAmbientPedestrians(Transform parent)
        {
            for(int i=0;i<14;i++)
            {
                float angle=i*Mathf.PI*2f/14f;
                Vector3 candidate=new Vector3(Mathf.Cos(angle)*88f,0,Mathf.Sin(angle)*88f);
                var npc=CreateHumanoid("City Resident "+(i+1),GroundPosition(candidate),Color.Lerp(new Color(.12f,.22f,.34f),new Color(.52f,.36f,.18f),(i%5)/4f),parent);
                var agent=npc.AddComponent<NavMeshAgent>();
                agent.speed=1.25f+(i%4)*.18f;agent.angularSpeed=260;agent.acceleration=6;agent.radius=.3f;agent.height=1.8f;
                npc.AddComponent<AmbientPedestrianAI>();
            }
        }

        private static void BuildTraffic(Transform parent)
        {
            var names=new[]{
                "police_suv.fbx","luxury_sports_coupe.fbx","performance_sedan.fbx","urban_suv.fbx",
                "police_interceptor_sedan.fbx","hypercar.fbx","police_motorcycle_i.fbx","street_sport_bike.fbx"
            };
            var routePositions=new[]{
                new Vector3(-60,0,-60),new Vector3(0,0,-60),new Vector3(60,0,-60),new Vector3(60,0,0),
                new Vector3(60,0,60),new Vector3(0,0,60),new Vector3(-60,0,60),new Vector3(-60,0,0)
            };
            var waypoints=new Transform[routePositions.Length];
            for(int i=0;i<routePositions.Length;i++)
            {
                var point=new GameObject("Traffic Lane Waypoint "+i);point.transform.SetParent(parent,false);
                point.transform.position=routePositions[i];waypoints[i]=point.transform;
            }
            for(int i=0;i<names.Length;i++)
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(VehicleFolder+"/"+names[i]);
                if(asset==null)throw new Exception("Required traffic vehicle asset missing: "+VehicleFolder+"/"+names[i]);
                var car=PrefabUtility.InstantiatePrefab(asset) as GameObject;
                if(car==null)car=UnityEngine.Object.Instantiate(asset);
                car.name="NextCrime Vehicle | "+Path.GetFileNameWithoutExtension(names[i]);
                car.transform.SetParent(parent,false);
                car.transform.position=routePositions[i]+Vector3.up*.1f;
                // Generated Blender vehicles face local +X; align that nose with the route direction.
                car.transform.rotation=Quaternion.LookRotation(routePositions[(i+1)%routePositions.Length]-routePositions[i],Vector3.up)*Quaternion.Euler(0f,-90f,0f);
                car.transform.localScale=Vector3.one;
                bool bike=names[i].Contains("bike")||names[i].Contains("motorcycle");
                var body=car.GetComponent<Rigidbody>();if(body==null)body=car.AddComponent<Rigidbody>();
                body.mass=bike?240f:1350f;body.centerOfMass=bike?new Vector3(0,-.22f,0):new Vector3(0,-.35f,0);
                var collider=car.GetComponent<Collider>();
                if(collider==null)
                {
                    var box=car.AddComponent<BoxCollider>();
                    box.center=bike?new Vector3(0,.9f,0):new Vector3(0,.72f,0);
                    box.size=bike?new Vector3(2.6f,1.6f,.85f):new Vector3(4.7f,1.45f,2.1f);
                }
                var seat=new GameObject("NC_DRIVER_SEAT");seat.transform.SetParent(car.transform,false);
                seat.transform.localPosition=bike?new Vector3(.12f,1.05f,0f):new Vector3(.42f,1.43f,-.43f);
                var exit=new GameObject("NC_EXIT_POINT");exit.transform.SetParent(car.transform,false);
                exit.transform.localPosition=seat.transform.localPosition+(bike?new Vector3(0f,-.85f,-.85f):new Vector3(0f,-1.1f,-1.35f));
                var camera=new GameObject("NC_SEATED_CAMERA");camera.transform.SetParent(car.transform,false);
                camera.transform.localPosition=seat.transform.localPosition+(bike?new Vector3(-.85f,.65f,0f):new Vector3(-1.1f,.72f,0f));
                var driverFacing=Quaternion.LookRotation(Vector3.right,Vector3.up);
                seat.transform.localRotation=driverFacing;
                exit.transform.localRotation=driverFacing;
                camera.transform.localRotation=driverFacing;
                Transform driverDoor=null;
                foreach(var child in car.GetComponentsInChildren<Transform>(true))
                    if(child.name.ToUpperInvariant().Contains("DOOR_HINGE")&&child.name.ToLowerInvariant().Contains("left")){driverDoor=child;break;}
                car.AddComponent<NextCrimeVehicleAudio>();
                var enter=car.AddComponent<VehicleEnterExitController>();
                enter.Configure(driverDoor,seat.transform,exit.transform,camera.transform);
                var drive=car.AddComponent<ArcadeVehicleDriveController>();drive.enabled=false;
                var traffic=car.AddComponent<AmbientTrafficDriver>();traffic.SetWaypoints(waypoints,(i+1)%waypoints.Length);
                if(names[i].StartsWith("police_",StringComparison.OrdinalIgnoreCase))
                    car.AddComponent<NextCrime.World.NextCrimePolicePursuitAI>();
                var driver=CreateHumanoid("NPC Driver "+(i+1),car.transform.position,new Color(.12f,.16f,.2f),parent);
                driver.transform.SetParent(seat.transform,false);
                driver.transform.localPosition=new Vector3(0f,-.35f,0f);
                PoseSeatedDriver(driver.transform);
                var agent=driver.AddComponent<NavMeshAgent>();agent.speed=1.8f;agent.enabled=false;
                var occupant=car.AddComponent<VehicleNpcDriverSeat>();
                occupant.Configure(driver.transform,seat.transform,exit.transform);
            }
        }

        private const string MinimalDiagnosticScenePath = "Assets/Scenes/NextCrime_Minimal_Diagnostic.unity";

        private static void CreateMinimalDiagnosticScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("NC Minimal Diagnostic Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.09f);
            camera.fieldOfView = 60f;
            camera.transform.position = new Vector3(0f, 1.5f, -5f);
            camera.transform.LookAt(new Vector3(0f, 0.5f, 0f));
            cameraObject.AddComponent<AudioListener>();

            var lightObject = new GameObject("NC Minimal Diagnostic Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            light.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "NC Minimal Diagnostic Cube";
            cube.transform.position = new Vector3(0f, 0.5f, 0f);
            cube.transform.localScale = Vector3.one;

            EditorSceneManager.SaveScene(scene, MinimalDiagnosticScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MinimalDiagnosticScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Prepare the isolated scene for Unity Build Automation using NEXTCRIME_MINIMAL_DIAGNOSTIC=1.</summary>
        public static void PrepareMinimalDiagnosticSceneForCloudBuild()
        {
            CreateMinimalDiagnosticScene();
            MinimalDiagnosticBuildActive = true;
            Debug.Log("[NC_MINIMAL_DIAG] Cloud Build minimal scene selected; Story scene generation is disabled.");
        }

        /// <summary>
        /// Builds a tiny standalone Android player without generating or loading the Story scene.
        /// This isolates Unity player-data/startup failures from Story assets and scene assembly.
        /// </summary>
        [MenuItem("NextCrime/Diagnostics/Build Minimal Android APK")]
        public static void BuildAndroidMinimalDiagnostic()
        {
            try
            {
                Debug.Log("[NC_MINIMAL_DIAG] BEGIN: Story scene generation and gameplay systems are bypassed.");
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string outputPath = Path.Combine(projectRoot, "Build/NextCrime-Minimal-Diagnostic.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                CreateMinimalDiagnosticScene();

                PlayerSettings.companyName = "NextCrime Studio";
                PlayerSettings.productName = "NextCrime Minimal Diagnostic";
                PlayerSettings.applicationIdentifier = "com.twodollar281.nextcrime";
                PlayerSettings.bundleVersion = "0.1.1-minimal-diagnostic";
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

                MinimalDiagnosticBuildActive = true;
                Debug.Log("[NC_MINIMAL_DIAG] SCENE_READY: one camera, one light, one cube; no Story assets.");
                Debug.Log("[NC_MINIMAL_DIAG] GRAPHICS_API=OpenGLES3; ARCH=ARM64; BACKEND=IL2CPP");

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { MinimalDiagnosticScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development | BuildOptions.AllowDebugging
                };
                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("Minimal diagnostic Android build failed: " +
                        report.summary.result + " / " + report.summary.totalErrors + " errors.");

                Debug.Log("[NC_MINIMAL_DIAG] APK_READY path=" + outputPath +
                    " bytes=" + report.summary.totalSize);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                MinimalDiagnosticBuildActive = false;
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("NextCrime/Story Mode/Build Android APK")]
        public static void BuildAndroid()
        {
            BuildAndroidInternal(false);
        }

        [MenuItem("NextCrime/Story Mode/Build Android DIAGNOSTIC APK")]
        public static void BuildAndroidDiagnostic()
        {
            BuildAndroidInternal(true);
        }

        private static void BuildAndroidInternal(bool diagnostic)
        {
            try
            {
                Debug.Log("[NC_BUILD] mode=" + (diagnostic ? "DIAGNOSTIC" : "RELEASE"));
                BuildStoryScene();
                string projectRoot=Directory.GetParent(Application.dataPath).FullName;
                string outputPath=Path.Combine(projectRoot,OutputPath);
                Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                PlayerSettings.companyName="NextCrime Studio";
                PlayerSettings.productName="NextCrime";
                PlayerSettings.applicationIdentifier="com.twodollar281.nextcrime";
                PlayerSettings.bundleVersion=diagnostic ? "0.1.0-diagnostic" : "0.1.0";
                PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android);

                // Pin GLES3 before BuildPlayer consumes Android player settings.
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                    new[] { GraphicsDeviceType.OpenGLES3 });
                Debug.Log("[NC_BUILD] graphicsAPIs="
                    + string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.Android)));

                var buildOptions = diagnostic
                    ? BuildOptions.Development | BuildOptions.AllowDebugging
                    : BuildOptions.None;
                var options=new BuildPlayerOptions
                {
                    scenes=new[]{ScenePath},
                    locationPathName=outputPath,
                    target=BuildTarget.Android,
                    options=buildOptions
                };
                var report=BuildPipeline.BuildPlayer(options);
                if(report.summary.result!=BuildResult.Succeeded)
                    throw new Exception("Android build failed: "+report.summary.result+" / "+report.summary.totalErrors+" errors.");
                Debug.Log("[NC_BUILD] APK_READY mode=" + (diagnostic ? "DIAGNOSTIC" : "RELEASE")
                    + " path=" + outputPath + " bytes=" + report.summary.totalSize);
                EditorApplication.Exit(0);
            }
            catch(Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}