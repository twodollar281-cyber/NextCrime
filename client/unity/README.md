# NextCrime Unity client

Unity **6000.6.12f1** project using URP 17.0.3. The Android client is an early playable-systems prototype, not a finished open-world release.

## Build the Android Story APK

The supported reproducible path is the GitHub Actions workflow **Build NextCrime Story Mode Android APK** (.github/workflows/story-android-build.yml). It:

1. Installs the pinned Blender 4.5.3 toolchain.
2. Generates the original city FBX/GLB/BLEND assets into the Unity project.
3. Generates the vehicle catalogue FBX/GLB/BLEND assets.
4. Runs NextCrime.Editor.NextCrimeStoryBuild.BuildAndroid in Unity 6000.6.12f1.
5. Publishes the installable NextCrime-Story.apk artifact.

The workflow requires valid UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD GitHub Actions secrets. A successful source-validation workflow is not an Android build and does not prove device gameplay.

The Unity Dashboard Cloud Build target does not run the repository's Blender asset-generation steps. If the generated FBX files are absent, runtime startup now creates a procedural fallback district instead of leaving the player in an empty scene. That fallback is a development safety net, not the final art environment.

## Art pipeline

The city generator in tools/blender/generate_city_assets.py creates an original mixed-use district with road corridors, intersections, facades, storefronts, glass, sidewalks, plaza elements, trees, street lights and parked vehicles. The vehicle generator in tools/blender/generate_vehicle_assets.py exports eight original vehicle variants.

These are procedural first-pass assets. They are not yet equivalent to bespoke AAA environment art: the project still needs authored texture atlases, richer unique architecture, detailed interiors, production character rigs, animation sets, decals, LODs, occlusion tuning and device profiling.

## Runtime systems currently present

- URP adaptive quality tiers, atmospheric lighting, post-processing and day/night lighting.
- Runtime startup wiring for player, camera follow, story systems, Android HUD and vehicle interaction.
- Landscape Android HUD with movement joystick, camera swipe, combat actions, vehicle controls, minimap, pause, settings and editable positions.
- Prototype third-person movement, camera orbit and hitscan combat.
- Two protagonist identity/switching framework.
- Story campaign catalogue, dialogue, objective triggers, checkpoint/retry and side-mission framework.
- Rigidbody arcade vehicle driving, entry/exit interaction, NPC driver seat evacuation and waypoint traffic.
- Rust UDP authoritative movement prototype in ../../server.

## Known production gaps

- The player and pedestrians still use procedural primitive geometry; final rigged character models and animation clips are not integrated.
- Story content and mission systems exist, but a complete 10-hour campaign has not been playtested or validated end-to-end.
- Vehicle handling, traffic density, NPC behavior and combat are prototypes requiring device tuning.
- Multiplayer is not ready for public play: authentication, secure sessions, reconnect, persistence, authoritative mission/economy systems and deployment remain incomplete.
- Android performance, memory, thermal behavior, touch ergonomics and device compatibility still require physical-device QA.

## Validation boundary

unity-story-validation.yml parses all C# files and checks source-level integration markers. It is not a substitute for Unity Editor compilation, an Android APK build, or testing on a real Android device.
