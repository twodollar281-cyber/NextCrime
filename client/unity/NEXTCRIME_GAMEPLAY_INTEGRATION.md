# NextCrime gameplay and opening integration

This branch contains an integrated first gameplay slice. It is still a prototype and requires Unity Editor and physical Android device validation.

## Runtime startup

NextCrimePresentationBootstrap runs after scene load and now performs a startup safety pass:

- Uses the authored NEXTCRIME | Open World City model when the Story build pipeline has imported it.
- Creates a procedural fallback district when a Cloud Build target has no generated city asset, avoiding the previous empty-scene result.
- Finds the Player-tagged character or creates a temporary player.
- Ensures the player has a CharacterController and third-person movement controller.
- Ensures the active Main Camera has an AudioListener and a PrototypeFollowCamera targeting the player, including when the scene already contained a camera.
- Ensures the story campaign, protagonist switcher and Android HUD are present.
- Configures imported vehicle roots, seats, exit points, colliders, Rigidbody and arcade driving.
- Starts the original opening sequence and main menu.

The fallback district is only a development safety net. It is not a substitute for the generated art pipeline or the final city.

## Android and player controls

- Left circular virtual joystick drives third-person movement.
- Sprint and jump feed the player controller.
- Right-side swipe rotates the third-person camera.
- Use button starts vehicle entry or exit when in range.
- HUD switches to vehicle mode while seated.
- Pause, quick phone panel, minimap, settings, haptics and editable control positions remain available.

## Vehicles

ArcadeVehicleDriveController consumes HUD throttle, steering, brake and handbrake values. It uses Rigidbody forces, lateral grip, a ground ray and speed limiting. It is an arcade prototype, not a finished WheelCollider suspension/tyre simulation.

Imported NextCrime car and motorcycle roots are auto-configured if present in the active scene. Cars use an imported left door hinge when found; bikes use a direct seat interaction. NPC driver occupants can vacate a vehicle before the player takes the seat.

Player is parented to the seat while driving. On exit the player is detached and the pedestrian controller/camera are restored.

## Combat

PlayerCombatController consumes touch fire, aim, reload and weapon-cycle inputs. It provides prototype hitscan firing, ammunition, reload timing and three weapon profiles (pistol, SMG, rifle). SimpleHealth exposes a damage receiver for target/NPC scripts.

The current prototype does not yet include production weapon meshes, full recoil/animation, robust NPC combat AI, authoritative multiplayer damage or server-side ammo persistence.

## Story

The campaign catalogue, dialogue controller, protagonist switcher, objective triggers, checkpoint/retry and side-job systems are present. The campaign has not yet been validated as a complete 10-hour player experience; mission pacing, branching, cutscenes, voice acting and end-to-end progression still need production work and playtesting.

## Opening cinematic

The opening is an original 13-second, three-shot camera sequence:

1. High aerial city reveal.
2. Lower street-level sweep.
3. Player-level push-in with NEXTCRIME title and “ONE CITY. A MILLION STORIES.”

Tap anywhere or use the on-screen skip control to enter the main menu. It uses original NextCrime branding and does not reproduce GTA footage, logo, music or assets.

## Verification boundary

Source files are committed to the GitHub branch. Source validation parses C# and checks integration markers; it does not prove Unity API compatibility, scene baking, an Android APK build, touch QA, vehicle handling, performance or cinematic quality on a physical device. Those checks are still required before calling the build release-ready.
