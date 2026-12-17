# NextCrime

**NextCrime** is an original open-world action game project, beginning with an Android-first playable vertical slice and a server-authoritative multiplayer foundation.

> Status: **early network prototype**. The Rust server now accepts local UDP sessions and replicates server-authored movement snapshots. There is still no playable 3D client, city, character art, vehicle system, account authentication, persistence, or production multiplayer deployment.

## Product direction

- Original fictional city and original characters, vehicles, missions, audio, and visual identity.
- Android-first client, designed for scalable multiplayer and future PC support.
- Dedicated authoritative servers: clients send inputs and requests; the server owns shared game state.
- Persistent accounts, player progression, inventory, and economy behind validated backend APIs.
- Performance budgets, profiling, crash reporting, and automated tests from the beginning.

## Initial technology direction

| Area | Direction |
|---|---|
| Game client | Unity (URP), C# — Android-first 3D production pipeline |
| Multiplayer authority | Rust dedicated server |
| Transport | UDP prototype with versioned messages; production security/reliability is not complete |
| Persistence | PostgreSQL (planned) |
| Backend APIs | Rust services; versioned HTTP APIs for account and persistence workflows |
| Build automation | GitHub Actions |

Technology choices are recorded in [Architecture](docs/ARCHITECTURE.md). This is a staged design, not a claim that all systems are integrated.

## Repository layout

```text
client/                Unity client (planned)
server/                Rust authoritative game server and UDP prototype
backend/               account and persistence services (planned)
shared/                protocol and shared contracts (planned)
infra/                 local development and deployment (planned)
docs/                  architecture, protocol, decisions, and development guides
tests/                 integration and load tests (planned)
.github/workflows/     CI automation
```

## Current server prototype

- HTTP health endpoint: `GET http://127.0.0.1:8080/health`
- UDP development endpoint: `127.0.0.1:9000`
- UDP protocol: version 1, 24-byte header, 1,200-byte maximum datagram.
- Messages: Hello, Welcome, Input, Heartbeat, Disconnect, Snapshot.
- Simulation: 20 Hz server tick; server-side movement normalization and coordinate validation.
- Session safety: 256-session development cap, 250 ms input timeout, 15-second idle expiry.
- CI includes a two-client UDP integration test that verifies a second peer receives the first peer's server-authoritative movement snapshot.
- Default binds are loopback-only. Do not expose this prototype to the public internet.

See [Network Protocol](docs/protocol/NETWORK_PROTOCOL.md) for the packet layout and security limitations.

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

- `NEXTCRIME_BIND`: HTTP health endpoint bind address (default `127.0.0.1:8080`).
- `NEXTCRIME_UDP_BIND`: UDP endpoint bind address (default `127.0.0.1:9000`).

The GitHub Actions server workflow currently checks formatting, Clippy, and unit tests. The current server CI run passed all three checks.

## Development milestones

1. **Foundation:** repository standards, architecture, Rust server skeleton, CI.
2. **Network vertical slice:** versioned UDP envelope, development sessions, server-authoritative movement, snapshots. Authentication and two-client integration are still pending.
3. **Playable city block:** one small optimized district, third-person controller, camera, one vehicle.
4. **Multiplayer gameplay:** parties, proximity interactions, missions, server validation.
5. **Persistence and economy:** accounts, inventory, safe transactions, moderation and telemetry.
6. **Scale and release:** load testing, deployment automation, Android profiling, closed testing.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [Security](SECURITY.md) before submitting changes. Never commit credentials, signing keys, production endpoints, or private player data.

## License

The repository currently contains an MIT license. Third-party engines, SDKs, assets, and dependencies remain subject to their own licenses.
