# NextCrime Unity client prototype

This folder contains the first Unity-side visual slice.

## Implemented in source

- Deterministic procedural district with road grid, broken lane markings, sidewalks, chamfered architectural building shells, window grids, roof details, trees, and street lighting.
- Runtime bootstrap, third-person follow camera, basic outdoor lighting, and a temporary player controller.
- The environment is not voxel-based. Building silhouettes are generated as architectural meshes; a few small street-furniture elements use primitives.

## Open in Unity

1. Install Unity 6.0.23f1 with Android Build Support (SDK/NDK and OpenJDK modules). The project uses URP 17.0.3 and UGUI 2.0.0.
2. Open this folder as a Unity project.
3. Create an empty scene and an empty GameObject named NextCrimeBootstrap.
4. Attach NextCrimeWorldBootstrap and press Play.
5. Switch Build Settings to Android after installing Android Build Support.

## Prototype limitations

- The player capsule is temporary; no final rigged character model is included.
- Procedural buildings are visual greybox shells, not finished high-detail art assets.
- The controller currently uses legacy Input Manager axes for editor testing. Android needs Input System touch controls.
- No vehicle, missions, production UI, or multiplayer client integration exists yet.
- Unity editor compilation and Android APK build have not been run in CI; Unity editor installation and licensing are required.
