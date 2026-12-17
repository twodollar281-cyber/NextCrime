# NextCrime Android controls

The Android HUD is created at runtime by `AndroidHUDAutoBootstrap`; no manually-authored Canvas is required.

## Included in this implementation

- Landscape-first, safe-area-friendly CanvasScaler layout for 1920x1080 reference resolution.
- Rounded dark/glass-style panels and restrained blue accent styling.
- Left virtual joystick connected to `PrototypeThirdPersonController`.
- Right-side swipe camera orbit connected to `PrototypeFollowCamera`.
- Sprint and jump touch controls.
- Context-sensitive on-foot / vehicle HUD switch from `VehicleEnterExitController`.
- Vehicle touch inputs exposed through `AndroidMobileInput`: steering, throttle, brake, and handbrake.
- Interaction button for vehicle enter/exit.
- Aim, fire, reload, and weapon-switch input states exposed for the combat layer.
- Runtime top-down minimap camera and player marker.
- Phone quick panel, pause panel, and mobile settings panel.
- Mission-status display and a player-roster panel with public integration methods.
- HUD size cycling and drag-to-reposition editing; edited button positions persist in PlayerPrefs.
- Haptics toggle persisted in PlayerPrefs.
- Landscape orientation and screen-awake behavior.
- Keyboard/gamepad movement fallback through Unity's legacy Input axes.

## Input integration contract

Gameplay systems can read the static `AndroidMobileInput` values:

- `Move`, `SprintHeld`, `JumpPressed`
- `Look`
- `InteractPressed`
- `Steering`, `Throttle`, `BrakeHeld`, `HandbrakeHeld`
- `AimHeld`, `FireHeld`, `ReloadPressed`, `ChangeWeaponPressed`

Use `ConsumeJump()` and `ConsumeInteract()` for one-shot actions so a tap is not processed repeatedly.

## Current integration boundaries

The current prototype player movement, camera orbit, and vehicle enter/exit consume Android input directly. Vehicle steering/throttle/braking are exposed for a vehicle physics controller, but a complete WheelCollider/Rigidbody driving controller is not yet present in the project. Aim/fire/reload/weapon-switch are exposed for a combat/weapon system, which is also not yet implemented. The mission display and player roster are UI integration points (`SetMissionStatus` / `SetPlayerRoster`), not live mission or multiplayer data until the game systems call them. Game progress auto-save/cloud persistence is not implemented; in multiplayer, authoritative progress should be saved by the server rather than trusting local PlayerPrefs.

## Scene requirements and validation

- Player object must be tagged `Player` and have a `CharacterController`.
- Main gameplay camera must be tagged `MainCamera`; add `PrototypeFollowCamera` and call `SetTarget(playerTransform)`.
- Imported vehicle roots need `VehicleEnterExitController` with driver door hinge, seat, exit point, and seated camera point assigned.
- The project currently uses Unity's legacy Input API. Keep Active Input Handling on `Input Manager (Old)` or `Both` until an Input System migration is performed.
- Unity Editor / Android device build and touch QA are still required. GitHub source commits alone do not prove that an APK compiles or that controls work on a physical device.
