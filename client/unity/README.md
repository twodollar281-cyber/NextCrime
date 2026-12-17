# NextCrime Unity client

Unity 6.0.23f1 project using URP 17.0.3.

## Art-first environment workflow

The old runtime-generated city block and capsule are retained only as optional greybox tools. They are disabled by default so they cannot be mistaken for the intended game art.

The Blender asset generator in `../../tools/blender/generate_city_assets.py` produces:
- `nextcrime-city-assets.fbx` — native Unity model import.
- `nextcrime-city-assets.glb` — interchange / preview copy.
- `nextcrime-city-assets.blend` — editable Blender source scene.

The GitHub Actions workflow **Generate NextCrime 3D city assets** publishes the FBX and BLEND files as the `nextcrime-city-assets` artifact. Download and extract that artifact, then copy `nextcrime-city-assets.fbx` into `Assets/Art/Environment/Generated/` in this Unity project. Unity imports FBX natively; no GLB importer plugin is required.

## One-click Unity preview

1. Open this folder as a Unity 6.0.23f1 project.
2. Copy the generated FBX to `Assets/Art/Environment/Generated/nextcrime-city-assets.fbx`.
3. Let Unity finish importing. The Editor asset postprocessor applies scale, mesh optimization, lightmap UV, and non-animated model import settings.
4. Run **NextCrime > Art Pipeline > Build City Preview Scene** from the Unity menu.
5. Open `Assets/Scenes/NextCrime_ArtPreview.unity` and inspect the generated architectural asset pack.

The preview builder creates a clean scene with a camera, directional sun, ambient lighting, and distance fog. It does not overwrite the existing project scenes.

## Current asset and quality status

The procedural city generator lays out a 4x4 mixed-use district with residential mid-rises, glass office towers, retail corners, road corridors, intersections, sidewalks, a central plaza, street trees, lights, parking, bus shelters and parked vehicles. This is a substantial procedural city blockout with facade detailing, not yet a finished AAA environment with bespoke texture atlases, interiors, traffic AI or tested LODs. It uses separate mesh objects and named PBR materials, but it is still a first architectural asset pass—not a finished AAA city, final map, or production-ready game environment. The next art pass must add bespoke high-resolution texture sets, richer street props, terrain, vegetation, interiors, decals, and optimized LOD variants.

## Current client status

- Unity project scaffold and URP 17.0.3 package manifest exist.
- Adaptive Android graphics director configures device-tier rendering, shadows, render scale, urban fog, HDR cameras and cinematic post-processing.
- Blender-to-Unity FBX/BLEND/GLB export pipeline is verified by GitHub Actions.
- Unity Editor import postprocessor and one-click preview-scene builder are included in source.
- Prototype third-person controller and follow camera exist for editor testing.
- Optional greybox district and capsule bootstrap are disabled by default.
- No finished rigged player, vehicle, mission gameplay, touch controls, or Unity multiplayer client is included yet.
- Unity editor compilation and Android APK build have not been run in CI; Unity editor installation and licensing are required.
