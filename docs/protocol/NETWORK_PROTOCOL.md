# NextCrime Network Protocol — Draft 0.1

**Status:** design contract only. No UDP session transport, packet codec, authentication, or client implementation exists yet.

## Transport decision

The real-time gameplay transport is planned around UDP because movement updates are latency-sensitive. Rust's standard networking API exposes UDP datagrams, but UDP itself is unordered and unreliable; the game protocol must therefore handle loss, duplication, and reordering explicitly. See the [Rust UdpSocket documentation](https://doc.rust-lang.org/std/net/struct.UdpSocket.html).

Reliable operations (account/session establishment, inventory transactions, purchases, moderation, and persistence) belong on authenticated HTTPS APIs or a separately specified reliable channel. Do not send secrets or trust client claims merely because a packet arrived over the gameplay transport.

## Message envelope

The binary wire format is not frozen. Every future datagram must carry equivalent fields:

| Field | Purpose |
| --- | --- |
| protocol_version | Reject incompatible clients before decoding gameplay payloads |
| message_type | Allowlisted message kind |
| session_id | Opaque server-issued session identifier |
| sequence | Monotonic sender sequence for duplicate/replay detection |
| client_tick | Client simulation reference; never authoritative server time |
| payload_length | Must match the actual bounded datagram payload |

The decoder must reject truncated packets, oversized payloads, unknown mandatory message types, invalid versions, and malformed numeric values before gameplay code runs.

## Initial message kinds

- **Hello / Welcome:** protocol negotiation and server-issued session data.
- **Input:** desired movement axes and buttons; never a client-supplied world position.
- **Snapshot:** server-authored player state and server tick.
- **Heartbeat / Disconnect:** liveness and orderly session teardown.

Authentication, encryption, key rotation, and denial-of-service controls must be designed before exposing a public UDP endpoint. Do not invent a home-grown cryptographic scheme.

## Server authority and movement rules

1. The server assigns player identity and owns authoritative position, velocity, health, inventory, and world state.
2. A client sends input intent, not a claimed transform.
3. Input sequence numbers must be monotonic per session. Duplicates and stale commands are discarded.
4. Simulation uses a fixed server tick. Client delta time is not accepted as authority.
5. Movement vectors are finite and normalized server-side to prevent diagonal speed boosts.
6. World bounds, movement speed, action rate limits, and collision rules are validated server-side.
7. Snapshots are generated from server state. Clients interpolate remote players and may predict their own movement, then reconcile against authoritative snapshots.

## Initial simulation constants

These are prototype defaults, not final gameplay tuning:

- Server simulation: 20 ticks/second.
- Horizontal movement cap: 7 world units/second.
- World coordinate guard: ±1,000,000 units.

The Rust simulation core currently implements fixed-tick input application, monotonic sequence checks, finite-number validation, vector normalization, and coordinate bounds. It is not yet connected to sockets or a shared world/session manager.

## Next implementation gates

- Freeze a versioned binary codec and strict maximum datagram size.
- Add session lifecycle and server-issued player IDs.
- Add UDP receive loop, rate limits, authentication, and snapshot broadcast.
- Add multi-client integration tests with packet loss/reordering simulation.
- Only then describe the feature as networked multiplayer.
