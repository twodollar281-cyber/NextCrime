# NextCrime roadmap

## M0 — Genesis foundation
- [x] Establish product direction and repository layout.
- [x] Record initial architecture and trust boundaries.
- [x] Add Rust workspace and HTTP health-check server.
- [x] Add CI for Rust formatting, linting, and tests.
- [x] Add Unity client source scaffold for the first visual slice.

## M1 — Network vertical slice
- [x] Define versioned client/server message schema.
- [ ] Add authenticated session handshake and reconnect lifecycle.
- [x] Verify two UDP clients exchange server-authoritative movement snapshots in an automated integration test.
- [ ] Spawn two Unity clients in a playable test arena.
- [x] Server-authoritative movement and snapshot replication prototype.
- [ ] Integration tests for malformed, stale, and unauthorized input.

## M2 — Android playable block
- [x] Retain the first procedural city-block only as an optional greybox tool (disabled by default).
- [x] Third-person camera and keyboard movement prototype for editor testing.
- [ ] Android touch controls and Input System integration.
- [ ] Replace temporary player capsule with an original rigged character and animation controller.
- [x] Add a Blender-to-Unity asset export pipeline (editable BLEND + native FBX + GLB interchange).\n- [ ] Replace the initial procedural architectural pack with fully authored, texture-rich modular production assets.
- [ ] Build the first art-directed city district with terrain, roads, modular facades, props, lighting, streaming boundaries, LODs, and occlusion culling.
- [ ] Camera, animation, collision, and one drivable vehicle.
- [ ] Device profiling and quality tiers.

## M3 — Multiplayer gameplay
- [ ] Parties and proximity interactions.
- [ ] Mission framework with server-owned objectives and rewards.
- [ ] Player moderation, reports, and abuse controls.

## M4 — Persistence and economy
- [ ] Account identity integration.
- [ ] Transactional inventory and currency ledger.
- [ ] Save/load, idempotency, audit events, and recovery tests.

## M5 — Production readiness
- [ ] Load, soak, and chaos testing.
- [ ] Deployment, monitoring, backups, and incident runbooks.
- [ ] Privacy review, security review, closed beta, and release gates.

A checked box means the work exists in the repository; it does not imply future milestones are implemented. The Unity client is currently source-only and has not been built with the Unity editor. The UDP endpoint is local-development only and is not production-secure.
