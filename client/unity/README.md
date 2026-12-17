# NextCrime Unity client

Unity 6.0.23f1 project using URP 17.0.3.

## Art-first environment workflow

The old runtime-generated city block and capsule are retained only as optional greybox tools. They are disabled by default so they cannot be mistaken for the intended game art.

The Blender asset generator in `../../tools/blender/generate_city_assets.py` produces:
- `nextcrime-city-assets.fbx` — native Unity model import.
- `nextcrime-city-assets.glb` — interchange / preview copy.
- `nextcrime-city-assets.blend` — editable Blender source scene.

The GitHub Actions workflow **Generate NextCrime 3D city assets** publishes these three files as the `nextcrime-city-assets` artifact. Download and extract the artifact, then copy the FBX into `Assets/Art/Environment/Generated/` in this Unity project. Unity imports FBX natively; no GLB importer plugin is required.

## Unity import settings

For the generated FBX:
- Scale factor: 1
- Import cameras and lights: off
- Import animation: off
- Generate lightmap UVs: on for static architecture
- Mesh compression: medium after visual inspection
- Mark static building meshes as Static; do not mark movable props static

Use separate material/texture atlases and LOD groups before expanding the district. The current generated architecture pack is a first importable asset set, not a finished AAA city, final map, or production-ready game environment.

## Current client status

- Unity project scaffold and URP package manifest exist.
- Prototype third-person controller and follow camera exist for editor testing.
- Optional greybox district and capsule bootstrap are disabled by default.
- No finished rigged player, vehicle, mission gameplay, touch controls, or Unity multiplayer client is included yet.
- Unity editor compilation and Android APK build have not been run in CI; Unity editor installation and licensing are required.
