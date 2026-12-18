# Architecture

## Product constraints

- Android is the first target; design for touch controls, thermal limits, variable GPU capability, storage limits, and intermittent connectivity.
- The first public milestone is a small, polished vertical slice, not a huge empty map.
- All shared multiplayer state is server-authoritative. A client may predict local presentation, but it cannot decide currency, inventory ownership, mission rewards, damage outcomes, or other players' authoritative transforms.
- Build original IP. Do not copy proprietary code, maps, characters, branding, audio, or assets from other games.
- Keep generated city meshes batched by 60 m sector and material; each source object's vertex buffer is copied once per material bucket, not once per face. Decorative fallback geometry should not carry unnecessary colliders.

## Initial stack decision

- **Client: Unity + URP + C#**. Chosen as the pragmatic Android-first production route: established mobile deployment and profiling workflow, broad device coverage, and a mature asset pipeline. Re-evaluate only through a written architecture decision backed by a representative device benchmark.
- **Dedicated server: Rust**. Strong memory safety and predictable resource control for long-lived network services.
- **Persistence: PostgreSQL**. Durable player/account and economy data.
- **Transport: UDP-based session transport**. Select a maintained implementation with encryption, congestion handling, packet sequencing, and NAT strategy before exposing public servers. Do not invent cryptography.
- **Backend APIs: versioned HTTPS** for account and durable operations; real-time simulation remains on dedicated game servers.

## Trust boundaries

1. The mobile client is untrusted.
2. The gateway validates identity and issues short-lived session credentials.
3. The game server validates every gameplay command and owns the authoritative simulation.
4. Persistence services validate ownership and transactional invariants.
5. Administrative actions require authorization, audit records, and rate limits.

## Multiplayer simulation

- Server tick rate is selected after profiling; begin with a configurable conservative target.
- Clients send input intent, never authoritative position or rewards.
- Server validates movement, cooldowns, interaction range, inventory, and mission state.
- Replication uses interest management so clients receive only relevant entities.
- Client-side prediction and interpolation are presentation techniques, not authority.
- Disconnects, reconnects, duplicate packets, stale inputs, and timeouts are explicit states.

## World and performance

- Build a single representative city block before expanding geography.
- Use additive scene/sector streaming, occlusion, LOD, baked lighting where appropriate, pooled objects, texture budgets, and adaptive quality.
- Define device tiers and frame-time/memory budgets before content production.
- Profile on physical low-, mid-, and high-tier Android devices. Editor FPS is not an acceptance test.
- Keep server simulation independent from rendering and client frame rate.

## Security and operations

- Never ship database credentials or server secrets in the app.
- Use TLS for HTTPS APIs and a vetted secure transport for sessions.
- Apply server-side rate limits, input validation, replay protection where needed, anti-cheat telemetry, and abuse moderation.
- Keep personal data minimal; document retention and deletion policies before launch.
- Add structured logs, metrics, health checks, backups, and incident procedures before public testing.

## Milestone exit criteria

A milestone is complete only when code is committed, tests pass, and its acceptance criteria are documented. See [ROADMAP.md](ROADMAP.md).