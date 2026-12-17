# NextCrime gameplay and opening integration

This branch now wires the Android touch HUD into the first playable gameplay slice.

## Runtime startup

`NextCrimePresentationBootstrap` runs after scene load. It:
- Finds the scene's Player-tagged character, or creates a temporary capsule player and follow camera if the scene has none.
- Attaches the prototype combat and health components.
- Finds vehicle roots by the NextCrime vehicle naming convention and configures seats, exit points, camera points, colliders, Rigidbody and arcade drive.
- Starts the original three-shot opening sequence once per loaded scene.

## Android and player controls

- Left virtual joystick drives third-person movement.
- Sprint and jump feed the player controller.
- Right-side swipe rotates the third-person camera.
- Use button starts vehicle entry or exit when in range.
- HUD switches to vehicle mode while seated.
- Pause, quick phone panel, mini-map, settings, haptics and editable control positions remain available.

## Vehicles

`ArcadeVehicleDriveController` consumes the HUD throttle, steering, brake and handbrake values. It uses Rigidbody forces, lateral grip, a ground ray and speed limiting. It is an arcade prototype, not a finished WheelCollider suspension/tyre simulation. Imported NextCrime car and motorcycle roots are auto-configured if present in the active scene. Cars use the imported left door hinge when found; bikes use a direct seat interaction.

Player is parented to the seat while driving, so the character and camera travel with the vehicle. On exit the player is detached and the pedestrian controller/camera are restored.

## Combat

`PlayerCombatController` consumes touch fire, aim, reload and weapon-cycle inputs. It provides prototype hitscan firing, ammunition, reload timing and three weapon profiles (pistol, SMG, rifle). `SimpleHealth` exposes a damage receiver for target/NPC scripts. The current prototype does not yet include weapon meshes, full recoil/animation, NPC AI, authoritative multiplayer damage or server-side ammo persistence.

## Opening cinematic

The opening is an original 13-second, three-shot camera sequence:
1. High aerial city reveal.
2. Lower street-level sweep.
3. Player-level push-in with NEXTCRIME title and “ONE CITY. A MILLION STORIES.”

Tap anywhere or press the on-screen skip control to enter gameplay. It is inspired by the scale and pacing of premium open-world game intros, but uses original NextCrime branding and does not reproduce GTA VI footage, logo, music or assets.

## Verification boundary

Source files are committed to the GitHub branch. This environment does not have Unity Editor or an Android device attached, so an Android APK compile, touch QA, vehicle handling tune, camera collision QA and cinematic visual QA are still pending. The systems are prototype-connected and must be tested in the Unity project before calling the build release-ready.
