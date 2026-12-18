# NextCrime Network Protocol — Draft 0.2

**Status:** local-development multiplayer prototype. The UDP endpoint is not production-secure and must not be exposed to the public internet.

## Transport and limits

The real-time prototype uses UDP with Tokio's asynchronous `UdpSocket` `recv_from` and `send_to` operations. UDP is connectionless and does not guarantee delivery, ordering, or source authenticity; packet loss, duplication, reordering, and spoofed source addresses must be expected. See the [Tokio UdpSocket documentation](https://docs.rs/tokio/latest/tokio/net/struct.UdpSocket.html).

- Default bind: `127.0.0.1:9000` (`NEXTCRIME_UDP_BIND` overrides it).
- Maximum accepted datagram: 1,200 bytes.
- Protocol magic: ASCII `NCR1`.
- Protocol version: 1.
- Server simulation cadence: 20 Hz (50 ms).
- Input is considered stale after 250 ms; idle input is reset to zero.
- Sessions expire after 15 seconds without a valid packet.
- The development server caps active sessions at 256.

## Binary envelope

All integers and floats are little-endian. Header size is exactly 24 bytes.

| Offset | Size | Field |
| --- | ---: | --- |
| 0 | 4 | Magic: `NCR1` |
| 4 | 1 | Protocol version |
| 5 | 1 | Message kind |
| 6 | 8 | Session ID |
| 14 | 8 | Sequence / server tick |
| 22 | 2 | Payload length |
| 24 | variable | Payload |

The datagram is rejected if the header is truncated, magic/version is wrong, payload length does not exactly match, or total size exceeds 1,200 bytes.

## Message kinds

| Kind | Direction | Payload |
| --- | --- | --- |
| 1 — Hello | Client → server | Empty; session ID must be zero |
| 2 — Input | Client → server | Three finite f32 values: movement X/Y/Z |
| 3 — Heartbeat | Client → server | Empty |
| 4 — Disconnect | Client → server | Empty |
| 129 — Welcome | Server → client | Empty; assigned session ID is in header |
| 130 — Snapshot | Server → client | One or more 20-byte player records: Player ID u64, then position X/Y/Z as f32 |

The server currently identifies a peer by its UDP source address and assigns a monotonically increasing development session ID. This is not authentication. A client must retain the session ID returned by Welcome and include it in subsequent messages.

## Authoritative simulation

1. Clients send movement intent, never a claimed position.
2. Server applies input at a fixed 20 Hz cadence and normalizes vectors to prevent diagonal speed boosts.
3. Client input sequence numbers must increase monotonically.
4. The server owns player position and emits a batched world snapshot to every connected peer. Each record is 20 bytes; a datagram carries up to 58 records (1,160-byte payload plus the 24-byte header), staying below the 1,200-byte limit. The packet header sequence is the global server tick.
5. Input is zeroed after 250 ms without a fresh input packet.
6. Sessions expire after 15 seconds without valid traffic.

## Security and production gates

The current endpoint is suitable only for local development and controlled testing. Before public deployment, implement authenticated session establishment, cryptographically secure session tokens, packet integrity/confidentiality using a vetted protocol, address validation/cookie challenge, per-IP and per-session rate limits, bounded session allocation, observability, and abuse controls. Do not invent cryptography. Reliable account, inventory, economy, moderation, and persistence operations must use authenticated HTTPS or a separately reviewed reliable channel.

## Current implementation boundary

The Rust server now has a UDP receive loop, versioned packet envelope, Hello/Welcome session setup, movement input, 20 Hz server snapshots batched into MTU-safe datagrams, heartbeat/disconnect handling, inactivity expiry, and packet codec/integration tests. This is a first networked prototype, not yet a playable 3D game: there is no Unity client, collision/physics, world streaming, account authentication, database persistence, or production security.
