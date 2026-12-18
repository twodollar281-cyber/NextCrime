# NextCrime

**NextCrime** is an original Android-first open-world action game project. The repository now contains a Unity/URP client prototype, procedural city and vehicle asset pipelines, story/gameplay systems, Android touch controls, and a Rust authoritative multiplayer server prototype.

> **Status: expanded gameplay-systems prototype — not a finished game.** The source now includes 180 ordered mission steps, account registration/login, signed multiplayer sessions and player movement/facing replication. Unity Editor compilation, Android installation, full mission playthrough, real-device performance, multiplayer deployment and public-security testing are still required.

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
| Story | 30 chapters, six ordered objectives per chapter, dialogue choices, checkpoint retry, mission-scoped hostile AI and optional side jobs |
| Protagonists | Runtime skinned mesh rig and procedural gait; bespoke FBX character art and motion-captured animation remain open |
| Audio | Central mix, procedural city/score/engine/tyre/weapon/UI/collision sounds, authored clip slots and Android system TTS fallback; recorded dialogue/music assets remain open |
| Vehicles | Rigidbody arcade driving, vehicle-specific seat/camera alignment, entry/exit, NPC driver takeover and eight-vehicle waypoint traffic |
| Multiplayer client | Account register/login UI, HTTPS account request, signed ticket, UDP movement/facing input, remote player interpolation |
| Multiplayer authority | Rust/Tokio server, HMAC-SHA256 tickets, Argon2 password hashes and SQLite account storage |
| Transport | Version 2 UDP development protocol; only player movement/facing is replicated |
| Persistence | PostgreSQL planned; durable player persistence is not implemented |
| Build automation | GitHub Actions source validation, asset generation and Unity Android build workflow |

## Repository layout

- client/unity/ — Unity Android game client.
- server/ — Rust authoritative server and UDP prototype.
- tools/blender/ — procedural city and vehicle asset generators.
- tools/validation/ — source-level validation scripts.
- docs/ — architecture, story and protocol documentation.
- .github/workflows/ — Rust CI, Unity source validation, asset generation and Android build automation.

## Current Rust server

- Health endpoint: GET http://127.0.0.1:8080/health
- Account registration/login: POST /auth/register and POST /auth/login.
- UDP endpoint: 127.0.0.1:9000; protocol v2.
- Authentication: Argon2 password hashes in SQLite, HMAC-SHA256 signed 24-hour tickets and a basic 10-request/minute source-IP throttle.
- Replication: authoritative player position and facing yaw, 20 Hz snapshots.
- Session safety: 256-session development cap, 250 ms input timeout, 15-second idle expiry and one active session per account.
- The multiplayer client is connected to the account and UDP protocol, but vehicles, combat, NPCs, missions, rooms/matchmaking and online persistence are not replicated yet.
- Default binds are loopback-only. The built-in HTTP listener is plain HTTP; public account traffic must go through a TLS reverse proxy.

See [Network Protocol](docs/protocol/NETWORK_PROTOCOL.md) for packet layout and security limitations.

## Deploy the multiplayer prototype

A Docker Compose deployment template is included for the current authenticated movement prototype.
It publishes HTTP account endpoints and the UDP realtime endpoint, persists the SQLite database,
and keeps the signing secret server-side. Public HTTP authentication still requires a TLS reverse proxy.

See [Server Deployment](docs/deployment/SERVER_DEPLOYMENT.md). This is not production matchmaking:
only player movement/facing are replicated; vehicle/combat/NPC/mission replication and online
progression remain future work.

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
- NEXTCRIME_AUTH_SECRET: required server-only HMAC key (32+ bytes).
- NEXTCRIME_DB_PATH: SQLite account database path (default nextcrime.sqlite3).
- NEXTCRIME_TRUST_PROXY: set true only behind a private trusted reverse proxy that overwrites X-Forwarded-For.

## Build the Android client

The **Generate NextCrime 3D city assets** workflow creates the city and vehicle FBX files and publishes them into the Unity project on the same branch. During an Android build, the Unity editor preprocessor detects those assets and assembles the authored city, baked NavMesh, story contacts, pedestrians and traffic scene. If the generated FBX files are absent, the editor retains the lightweight fallback scene instead.

For a standalone APK from GitHub Actions, use **Build NextCrime Story Mode Android APK**. That workflow regenerates the assets and requires UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD secrets. Source validation or successful asset generation alone does not mean an APK has been built or tested.

See [Unity client documentation](client/unity/README.md) for the build path and known production gaps.

## Development milestones

1. **Foundation:** repository standards, architecture, Rust server and CI.
2. **Network vertical slice:** account registration/login, signed tickets and server-authoritative movement/facing snapshots.
3. **Playable Android slice:** city, rigged protagonist prototype, touch controls, 180-step campaign framework, audio system and vehicles.
4. **Multiplayer gameplay:** vehicle/combat/NPC/mission replication, rooms, matchmaking and server validation.
5. **Persistence and economy:** online progression, inventory, safe transactions, audit events and recovery tests.
6. **Production readiness:** Unity APK/device QA, load/soak testing, deployment, monitoring, privacy/security review and closed beta.

A feature existing in source does not mean it is complete, balanced, or device-tested. The Unity client remains a prototype and the Rust UDP endpoint is local-development only.

## Contributing and security

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [SECURITY.md](SECURITY.md) before submitting changes. Never commit credentials, signing keys, production endpoints or private player data.

## License

The repository currently contains an MIT license. Third-party engines, SDKs and assets remain subject to their own licenses.
