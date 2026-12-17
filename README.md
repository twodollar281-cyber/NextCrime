# NextCrime

**NextCrime** is an original open-world action game project, beginning with an Android-first playable vertical slice and a server-authoritative multiplayer foundation.

> Status: **Genesis / architecture and foundation**. This repository is not yet a playable game. No multiplayer, world, assets, or performance claims are considered complete until implemented and tested.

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
| Transport | UDP-based session transport; reliability and encryption selected during implementation |
| Persistence | PostgreSQL |
| Backend APIs | Rust services; versioned HTTP APIs for account and persistence workflows |
| Build automation | GitHub Actions |

Technology choices are recorded in [Architecture](docs/ARCHITECTURE.md). This is a staged design, not a claim that these systems are already integrated.

## Repository layout

```text
game/                 Unity client (planned)
server/               Rust authoritative game server
backend/              account and persistence services (planned)
shared/               protocol and shared contracts
infra/                local development and deployment (planned)
docs/                 architecture, decisions, and development guides
tests/                integration and load tests (planned)
.github/workflows/    CI automation
```

## Development milestones

1. **Foundation:** repository standards, architecture, Rust server skeleton, CI.
2. **Network vertical slice:** connect, authenticate session, spawn two test clients, replicate movement.
3. **Playable city block:** one small optimized district, third-person controller, camera, one vehicle.
4. **Multiplayer gameplay:** parties, proximity interactions, missions, server validation.
5. **Persistence and economy:** accounts, inventory, safe transactions, moderation and telemetry.
6. **Scale and release:** load testing, deployment automation, Android profiling, closed testing.

## Build the server

Requirements: Rust stable toolchain.

```bash
cd server
cargo test --workspace
cargo run -p nextcrime-server
```

The initial server is a development health-check skeleton only. It does not yet implement player sessions or gameplay networking.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [Security](SECURITY.md) before submitting changes. Never commit credentials, signing keys, production endpoints, or private player data.

## License

The repository currently contains an MIT license. Third-party engines, SDKs, assets, and dependencies remain subject to their own licenses.