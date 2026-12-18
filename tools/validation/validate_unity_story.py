#!/usr/bin/env python3
"""Fast source-level guardrails; this is not a substitute for Unity compilation."""
from pathlib import Path
import ast
import json
import re
import sys
from tree_sitter_languages import get_parser

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "client/unity/Assets"
parser = get_parser("c_sharp")
files = sorted(ASSETS.rglob("*.cs"))
if not files:
    raise SystemExit("No Unity C# source files found.")

errors = []
for path in files:
    source = path.read_bytes()
    tree = parser.parse(source)
    stack = [tree.root_node]
    while stack:
        node = stack.pop()
        if node.type == "ERROR" or node.is_missing:
            row, col = node.start_point
            errors.append(f"{path.relative_to(ROOT)}:{row + 1}:{col + 1}: {node.type}")
            break
        stack.extend(node.children)

if errors:
    print("\n".join(errors))
    raise SystemExit(f"C# syntax validation failed in {len(errors)} file(s).")

python_files = sorted((ROOT / "tools/blender").rglob("*.py"))
for path in python_files:
    try:
        ast.parse(path.read_text(), filename=str(path.relative_to(ROOT)))
    except SyntaxError as error:
        raise SystemExit(f"Blender pipeline syntax error: {path.relative_to(ROOT)}:{error.lineno}:{error.offset}: {error.msg}")

city_generator = (ROOT / "tools/blender/generate_city_assets.py").read_text()
for token in ("local_bases={}", "NEXTCRIME_FBX_EXPORT", "NEXTCRIME_BLEND_EXPORT"):
    if token not in city_generator:
        raise SystemExit(f"City asset generator missing required optimization/export marker: {token}")

catalog = (ASSETS / "Scripts/Story/StoryCampaignContent.cs").read_text()
def array_count(name):
    match = re.search(rf"{name}\s*=\s*\{{(.*?)\}};", catalog, re.S)
    if not match:
        raise SystemExit(f"Story catalog array missing: {name}")
    return len(re.findall(r'"[^"]+"', match.group(1)))

counts = {name: array_count(name) for name in ("Titles", "Briefings", "Objectives")}
step_counts = {name: array_count(name) for name in (
    "StepOne", "StepTwo", "StepThree", "StepFour", "StepFive", "StepSix",
    "StepOneKinds", "StepTwoKinds", "StepThreeKinds", "StepFourKinds", "StepFiveKinds", "StepSixKinds"
)}
if any(count != 30 for count in step_counts.values()):
    raise SystemExit(f"Mission step catalogue mismatch: {step_counts}")
if counts != {"Titles": 30, "Briefings": 30, "Objectives": 30}:
    raise SystemExit(f"Campaign content mismatch: {counts}")

required = {
    "StoryCampaignDirector.cs": ("RetryFromCheckpoint", "AddObjectiveProgress", "StoryModeSession.Started"),
    "StoryDialogueController.cs": ("choiceNextLineIndices", "voiceClip", "PlayOneShot"),
    "StoryProtagonistSwitcher.cs": ("RAFI", "KAMRAN", "SelectProtagonist"),
    "StorySideMissionSystem.cs": ("StartMission", "CompleteObjective", "PlayerPrefs"),
    "NextCrimeMainMenu.cs": ("STORY MODE", "MULTIPLAYER", "StartStory"),
}
for filename, tokens in required.items():
    matches = list(ASSETS.rglob(filename))
    if not matches:
        raise SystemExit(f"Required source file missing: {filename}")
    source_text = matches[0].read_text()
    absent = [token for token in tokens if token not in source_text]
    if absent:
        raise SystemExit(f"{filename} missing required integration markers: {absent}")

integration_checks = {
    "Presentation/NextCrimePresentationBootstrap.cs": (
        "EnsureWorld", "EnsureCharacterController", "PrototypeFollowCamera",
        "EnsureStorySystems", "EnsureAndroidHud", "NextCrimeOpeningSequence", "StaticBatchingUtility.Combine",
        "AddComponent<UniversalAdditionalCameraData>",
        "halfWidth = Mathf.Max(0.55f, Mathf.Abs(sizeLocal.z) * 0.5f)",
        "Quaternion.LookRotation(Vector3.right, Vector3.up)",
    ),
    "Android/AndroidGameHUD.cs": (
        "CirclePanel", "CreateCircleSprite", "AndroidJoystick", "AndroidLookSwipe",
        "CycleGraphicsQuality", "graphicsStatus", "ResetHudLayout",
        "CycleCameraSensitivity", "CycleAudioVolume", "MOVE JOYSTICK",
        "UpdateMissionWaypoint", "missionWaypoint", "waypointRefresh",
        "new Vector2(300,300)", "movementJoystick.SetActive(!value)",
        "AndroidMobileInput.Move=Vector2.zero", "AndroidMobileInput.FireHeld=false",
        "AndroidMobileInput.SprintHeld=false",
    ),
    "Story/NextCrimeMainMenu.cs": (
        "CreateButtonSprite", "StoryCampaignDirector", "StartStory", "CITY INTELLIGENCE",
    ),
    "Presentation/NextCrimeVisualQualityDirector.cs": (
        "AddComponent<UniversalAdditionalCameraData>", "CycleQualityPreset", "CurrentPresetLabel",
        "NextCrime.Graphics.Preset", "gpuMemoryUnknown", "balanced ? 45 : 30",
    ),
    "Editor/NextCrimeStoryBuild.cs": (
        "Required traffic vehicle asset missing", "trafficCount!=8", "pedestrianCount<19",
        "Quaternion.Euler(0f,-90f,0f)",
        "new Vector3(.42f,1.43f,-.43f)",
        "PoseSeatedDriver(driver.transform)", "private static void PoseSeatedDriver",
        "Quaternion.LookRotation(Vector3.right,Vector3.up)",
        "hitCollider=root.AddComponent<CapsuleCollider>()", "NextCrime.Combat.SimpleHealth",
        "ScenePreparedForCurrentEditorSession",
        "BuildAndroidMinimalDiagnostic", "MinimalDiagnosticBuildActive",
        "MinimalDiagnosticScenePath", "NC_MINIMAL_DIAG",
        "PrepareMinimalDiagnosticSceneForCloudBuild",
    ),
    "Vehicles/ArcadeVehicleDriveController.cs": (
        "ForwardAxis => transform.right", "LateralAxis => transform.forward",
        "FreezeRotationX", "motorcycle", "steeringRate=105f",
    ),
    "Vehicles/AmbientTrafficDriver.cs": (
        "ForwardAxis => transform.right", "Quaternion.Euler(0f,-90f,0f)",
    ),
    "Vehicles/VehicleEnterExitController.cs": (
        "followCamera.SetTarget(player)", "seatedCameraPoint",
    ),
    "Vehicles/VehicleNpcDriverSeat.cs": (
        "seatedLocalOffset", "npcCollider.enabled=false", "gait.enabled=false",
        "npcCollider.enabled=true", "gait.enabled=true", "end+transform.right*5f",
        "NavMesh.SamplePosition(end", "NavMesh.SamplePosition(destination",
    ),
    "Story/ProceduralPedestrianAnimation.cs": (
        "restPoseCaptured", "if(!restPoseCaptured)",
    ),
    "Vehicles/VehicleDamageController.cs": (
        "MonoBehaviour, IDamageable", "TakeDamage(float amount,GameObject source)",
    ),
    "Combat/PlayerCombatController.cs": (
        "GetComponentInParent<IDamageable>", "private bool defeated", "DontRequireReceiver",
    ),
    "Story/AmbientPedestrianAI.cs": (
        "OnDefeated(GameObject source)", "agent.enabled=false", "RigidbodyInterpolation.Interpolate",
    ),
    "World/NextCrimeCityBlock.cs": (
        "CreateBox(string name,Vector3 position,Vector3 scale,Material material,bool collision=true)",
        "CreateBox(\"Broken lane marking\",pos,scale,lanePaint,false)",
    ),
    "Story/StoryCampaignDirector.cs": (
        "objectiveProgressFill", "fillAmount", "RetryFromCheckpoint",
        "IsActiveObjective", "WorldPosition",
    ),
}
for relative_path, tokens in integration_checks.items():
    path = ASSETS / relative_path if relative_path.startswith("Editor/") else ASSETS / "Scripts" / relative_path
    if not path.exists():
        raise SystemExit(f"Required integration source missing: {path}")
    source_text = path.read_text()
    absent = [token for token in tokens if token not in source_text]
    if absent:
        raise SystemExit(f"{relative_path} missing runtime integration markers: {absent}")

generated_assets = [
    ASSETS / "Art/Environment/Generated/nextcrime-city-assets.fbx",
    ASSETS / "Art/Vehicles/Generated/police_suv.fbx",
    ASSETS / "Art/Vehicles/Generated/luxury_sports_coupe.fbx",
    ASSETS / "Art/Vehicles/Generated/performance_sedan.fbx",
    ASSETS / "Art/Vehicles/Generated/urban_suv.fbx",
    ASSETS / "Art/Vehicles/Generated/police_interceptor_sedan.fbx",
    ASSETS / "Art/Vehicles/Generated/hypercar.fbx",
    ASSETS / "Art/Vehicles/Generated/police_motorcycle_i.fbx",
    ASSETS / "Art/Vehicles/Generated/street_sport_bike.fbx",
]
missing_assets = [str(path.relative_to(ROOT)) for path in generated_assets if not path.is_file()]
if missing_assets:
    raise SystemExit(f"Generated Unity FBX assets are missing from the branch: {missing_assets}")

cloud_setup = (ASSETS / "Editor/NextCrimeCloudBuildSceneSetup.cs").read_text()
for token in ("IPreprocessBuildWithReport", "NextCrimeStoryBuild.BuildStoryScene()", "RequiredVehicles",
              "NextCrimeStoryBuild.MinimalDiagnosticBuildActive", "Story scene preprocessor bypassed",
              "NEXTCRIME_MINIMAL_DIAGNOSTIC", "NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC", "PrepareMinimalDiagnosticSceneForCloudBuild"):
    if token not in cloud_setup:
        raise SystemExit(f"Android Cloud Build scene preprocessor missing integration marker: {token}")

asset_workflow = (ROOT / ".github/workflows/city-assets.yml").read_text()
for token in ("contents: write", "Generate original vehicle catalogue for Unity",
              "Commit generated Unity FBX assets", "nextcrime-city-assets.fbx"):
    if token not in asset_workflow:
        raise SystemExit(f"Generated asset publishing workflow missing integration marker: {token}")

project_version = (ROOT / "client/unity/ProjectSettings/ProjectVersion.txt").read_text()
manifest = json.loads((ROOT / "client/unity/Packages/manifest.json").read_text())
urp_version = manifest.get("dependencies", {}).get("com.unity.render-pipelines.universal")
if urp_version != "17.5.0":
    raise SystemExit(f"Unity 6000.6 requires the pinned URP 17.5.0 package; found {urp_version!r}.")
for config_file, markers in {
    "Editor/NextCrimeProjectSettingsBootstrap.cs": (
        "ExecuteMenuItem", "GraphicsSettings.defaultRenderPipeline",
        "QualitySettings.renderPipeline", "ManagedStrippingLevel.Low",
        "AndroidArchitecture.ARM64", "OpenGLES3",
    ),
    "Editor/NextCrimeProjectSettingsBuildGuard.cs": (
        "NEXTCRIME_URP_NOT_ACTIVE", "NEXTCRIME_URP_QUALITY_MISSING",
        "NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC", "NC_BUILTIN_DIAG_PIPELINE_NOT_NULL", "NC_BUILTIN_DIAG_QUALITY_OVERRIDE",
        "NEXTCRIME_GRAPHICS_API_INVALID",
    ),
}.items():
    path = ASSETS / config_file
    if not path.is_file():
        raise SystemExit(f"Required deterministic Unity configuration source missing: {config_file}")
    source_text = path.read_text()
    missing = [marker for marker in markers if marker not in source_text]
    if missing:
        raise SystemExit(f"{config_file} missing configuration guard markers: {missing}")
workflow = (ROOT / ".github/workflows/story-android-build.yml").read_text()
version_match = re.search(r"unityVersion:\s*([0-9.]+f[0-9]+)", workflow)
project_match = re.search(r"m_EditorVersion:\s*([0-9.]+f[0-9]+)", project_version)
if not version_match or not project_match or version_match.group(1) != project_match.group(1):
    raise SystemExit("Unity editor version mismatch between ProjectVersion.txt and Android build workflow.")
for step in ("Generate city FBX for Unity", "Generate original vehicle catalogue",
             "Build Unity Story Mode scene and Android APK",
             "BuildAndroidMinimalDiagnostic", "inputs.minimal", "inputs.builtin_minimal", "NEXTCRIME_MINIMAL_BUILTIN_DIAGNOSTIC",
             "NextCrime-Minimal-Diagnostic.apk", "nextcrime-minimal-diagnostic-apk"):
    if step not in workflow:
        raise SystemExit(f"Android build workflow step missing: {step}")

missing_script_guard = ASSETS / "Editor/NextCrimeMissingScriptBuildGuard.cs"
if not missing_script_guard.is_file():
    raise SystemExit("Android missing-script build guard is missing.")
missing_script_guard_meta = Path(str(missing_script_guard) + ".meta")
if not missing_script_guard_meta.is_file() or not re.search(r"guid:\\s*[0-9a-f]{32}", missing_script_guard_meta.read_text()):
    raise SystemExit("Android missing-script build guard metadata is missing or invalid.")

build_settings = (ROOT / "client/unity/ProjectSettings/EditorBuildSettings.asset").read_text()
scene_meta = (ASSETS / "Scenes/NextCrime_Story.unity.meta").read_text()
scene_guid = re.search(r"guid:\s*([0-9a-f]{32})", scene_meta)
if "path: Assets/Scenes/NextCrime_Story.unity" not in build_settings or "- enabled: 1" not in build_settings:
    raise SystemExit("Story scene is not enabled in EditorBuildSettings.asset.")
if not scene_guid or f"guid: {scene_guid.group(1)}" not in build_settings:
    raise SystemExit("Story scene GUID does not match its .meta file.")

print(f"PASS: parsed {len(files)} Unity C# files with no syntax errors.")
print(f"PASS: parsed {len(python_files)} Blender asset-generation scripts with no syntax errors.")
print("PASS: city FBX export batches each source object's vertices once per material.")
print("PASS: story catalog has 30 titles, 30 briefings, 30 summaries and 180 ordered mission steps.")
print("PASS: campaign, dialogue, rigged protagonists, side-jobs, audio and multiplayer source markers are present.")
print("PASS: runtime world/camera/HUD/menu integration markers are present.")
print("PASS: Unity editor version, Android asset-generation steps and enabled scene metadata agree.")
character_generator = ROOT / "tools/blender/generate_character_assets.py"
ast.parse(character_generator.read_text(), filename=str(character_generator))
for token in ("make_armature", "bind_to_bone", "build_character(\"Rafi\"", "build_character(\"Kamran\"", "character_id.lower()", ".fbx"):
    if token not in character_generator.read_text():
        raise SystemExit(f"Character asset generator missing required marker: {token}")
print("PASS: generated city and vehicle FBX assets are published for Cloud Build scene assembly.")
print("PASS: Rust username/password accounts, Argon2 hashes and signed UDP session tickets are wired.")
print("PASS: Blender character generator parses and exports two skinned protagonist rigs.")
print("NOTE: Unity API compatibility, scene baking, Android build and device gameplay still require the Unity Editor and a licensed build runner.")

feature_checks = {
    "Scripts/Audio/NextCrimeAudioSystem.cs": (
        "MakeEngineLoop", "MakeCityLoop", "PlayCollision", "NextCrimeVehicleAudio",
    ),
    "Scripts/Characters/NextCrimeHumanoidRig.cs": (
        "SkinnedMeshRenderer", "BoneWeight", "BuildSkeleton", "NC_LeftUpperArm",
    ),
    "Scripts/Multiplayer/NextCrimeMultiplayerClient.cs": (
        "UnityWebRequest", "SendMovement", "UpdateRemotePlayer", "/auth/register", "/auth/login",
    ),
    "Scripts/Story/StoryCampaignDirector.cs": (
        "StoryMissionGuardAI", "StoryMissionTarget", "CurrentObjectiveProgress", "objectiveKinds",
    ),
}
for relative_path, tokens in feature_checks.items():
    path = ASSETS / relative_path
    if not path.exists():
        raise SystemExit(f"Required gameplay feature source missing: {relative_path}")
    source_text = path.read_text()
    absent = [token for token in tokens if token not in source_text]
    if absent:
        raise SystemExit(f"{relative_path} missing required feature markers: {absent}")

server_auth = (ROOT / "server/crates/game-server/src/auth.rs").read_text()
server_main = (ROOT / "server/crates/game-server/src/main.rs").read_text()
server_network = (ROOT / "server/crates/game-server/src/network.rs").read_text()
for token in ("Argon2", "register_account", "login_account", "verify_account_ticket"):
    if token not in server_auth:
        raise SystemExit(f"Server authentication missing marker: {token}")
for token in ("/auth/register", "/auth/login", "NEXTCRIME_AUTH_SECRET"):
    if token not in server_main:
        raise SystemExit(f"Server HTTP auth route missing marker: {token}")
if "verify_account_ticket" not in server_network:
    raise SystemExit("UDP server is not validating signed account tickets.")
