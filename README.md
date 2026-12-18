# NextCrime

**NextCrime** is an original Android-first open-world action game project. The repository now contains a Unity/URP client prototype, procedural city and vehicle asset pipelines, story/gameplay systems, Android touch controls, and a Rust authoritative multiplayer server prototype.

> **Status: early playable-systems prototype — not a finished game.** Core client systems and story scaffolding exist, but final art, end-to-end mission QA, device performance validation, secure multiplayer, authentication and production deployment are still incomplete.

## Product direction

- Original fictional city, characters, vehicles, missions, audio and visual identity.
- Android-first client with scalable quality tiers and future PC support.
- Dedicated authoritative servers: clients send inputs and requests; the server owns shared game state.
- Persistent accounts, progression, inventory and economy behind validated backend APIs.
- Performance budgets, profiling, crash reporting and automated tests from the beginning.

## Technology

| Area | Current implementation |
|---|---|
| Game client | Unity 6000.6.12f1, URP 17, C# |
| City and vehicle assets | Blender procedural generation; FBX/GLB/BLEND exports |
| Android controls | Runtime touch HUD, floating joystick, camera swipe, combat/vehicle layouts, editable control positions, camera sensitivity, haptics and master-volume settings |
| Story | Campaign catalogue, dialogue, objective triggers, checkpoints, retries and side jobs |
| Vehicles | Rigidbody arcade driving, vehicle-specific seat/camera alignment, entry/exit, NPC driver takeover and eight-vehicle waypoint traffic |
| Multiplayer authority | Rust dedicated-server prototype |
| Transport | Versioned UDP development protocol; production security/reliability is incomplete |
| Persistence | PostgreSQL planned; durable player persistence is not implemented |
| Build automation | GitHub Actions source validation, asset generation and Unity Android build workflow |

## Repository layout

- client/unity/ — Unity Android game client.
- server/ — Rust authoritative server and UDP prototype.
- tools/blender/ — procedural city and vehicle asset generators.
- tools/validation/ — source-level validation scripts.
- docs/ — architecture, story and protocol documentation.
- .github/workflows/ — Rust CI, Unity source validation, asset generation and Android build automation.

## Current Rust server prototype

- HTTP health endpoint: GET http://127.0.0.1:8080/health
- UDP development endpoint: 127.0.0.1:9000
- UDP protocol: version 1, 24-byte header, 1,200-byte maximum datagram.
- Messages: Hello, Welcome, Input, Heartbeat, Disconnect and Snapshot.
- Simulation: 20 Hz server tick; server-side movement normalization and coordinate validation.
- Session safety: 256-session development cap, 250 ms input timeout, 15-second idle expiry.
- CI includes a two-client UDP integration test for server-authoritative movement snapshots.
- Default binds are loopback-only. Do not expose this prototype to the public internet.

See [Network Protocol](docs/protocol/NETWORK_PROTOCOL.md) for packet layout and security limitations.

## Build and test the server

Requirements: Rust stable toolchain.

```bash
cd server
cargo fmt --all -- --check
cargo clippy --workspace --all-targets -- -D warnings
cargo test --workspace
cargo run -p nextcrime-server
```

Environment overrides:

- NEXTCRIME_BIND: HTTP health endpoint bind address (default 127.0.0.1:8080).
- NEXTCRIME_UDP_BIND: UDP endpoint bind address (default 127.0.0.1:9000).

## Build the Android client

The **Generate NextCrime 3D city assets** workflow creates the city and vehicle FBX files and publishes them into the Unity project on the same branch. During an Android build, the Unity editor preprocessor detects those assets and assembles the authored city, baked NavMesh, story contacts, pedestrians and traffic scene. If the generated FBX files are absent, the editor retains the lightweight fallback scene instead.

For a standalone APK from GitHub Actions, use **Build NextCrime Story Mode Android APK**. That workflow regenerates the assets and requires UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD secrets. Source validation or successful asset generation alone does not mean an APK has been built or tested.

See [Unity client documentation](client/unity/README.md) for the build path and known production gaps.

## Development milestones

1. **Foundation:** repository standards, architecture, Rust server skeleton and CI.
2. **Network vertical slice:** versioned UDP envelope, development sessions and server-authoritative movement snapshots. Authentication and production hardening remain open.
3. **Playable Android slice:** city, player, touch controls, story loop, vehicles and device profiling.
4. **Multiplayer gameplay:** authenticated sessions, parties, proximity interactions, missions and server validation.
5. **Persistence and economy:** accounts, inventory, safe transactions, audit events and recovery tests.
6. **Production readiness:** load/soak testing, deployment, monitoring, privacy/security review and closed beta.

A feature existing in source does not mean it is complete, balanced, or device-tested. The Unity client remains a prototype and the Rust UDP endpoint is local-development only.

## Contributing and security

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [SECURITY.md](SECURITY.md) before submitting changes. Never commit credentials, signing keys, production endpoints or private player data.

## License

The repository currently contains an MIT license. Third-party engines, SDKs and assets remain subject to their own licenses.
