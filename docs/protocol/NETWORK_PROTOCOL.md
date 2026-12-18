# NextCrime Network Protocol — Draft 0.3

**Status:** authenticated movement-replication prototype. It is not a production-ready multiplayer service: the transport is UDP without encryption, world state is limited to player movement/facing, and deployment still needs hardening.

## Transport and limits

- HTTP account API: `POST /auth/register` and `POST /auth/login`.
- HTTP default bind: `127.0.0.1:8080`; override with `NEXTCRIME_BIND`.
- UDP default bind: `127.0.0.1:9000`; override with `NEXTCRIME_UDP_BIND`.
- Required server-only signing key: `NEXTCRIME_AUTH_SECRET` (minimum 32 bytes; never place it in the Unity client).
- Optional trusted reverse proxy mode: `NEXTCRIME_TRUST_PROXY=true`; only enable when the HTTP listener is private and the proxy overwrites `X-Forwarded-For`.
- Account database: SQLite at `NEXTCRIME_DB_PATH`, default `nextcrime.sqlite3`.
- Public account requests must go through an HTTPS reverse proxy. The built-in HTTP listener is plain HTTP and should remain private behind that proxy.
- Maximum accepted UDP datagram: 1,200 bytes.
- Protocol magic: ASCII `NCR1`.
- Protocol version: 2.
- Server simulation cadence: 20 Hz (50 ms).
- Input is considered stale after 250 ms; idle movement is reset to zero.
- Sessions expire after 15 seconds without a valid packet.
- Maximum active sessions: 256.

## Account authentication

1. A player registers with a username (3–24 ASCII letters, digits, `_` or `-`) and password (10–128 characters).
2. Passwords are stored as Argon2 password hashes in the server's SQLite database; plaintext passwords are not persisted.
3. Login verifies the stored Argon2 hash and returns a server-signed, 24-hour account ticket.
4. The server signs tickets with HMAC-SHA256 using `NEXTCRIME_AUTH_SECRET`.
5. The Unity client sends the ticket in the UDP Hello payload. The UDP server rejects missing, expired, modified, or incorrectly signed tickets before creating a session.
6. The account password stays in the connection form's memory and is not stored in PlayerPrefs. The player must log in again after reconnecting.

The account API applies a basic limit of 10 registration/login requests per source IP per 60 seconds. Behind a reverse proxy, enable `NEXTCRIME_TRUST_PROXY=true` only when the proxy overwrites `X-Forwarded-For`. Password reset, email recovery, social login, account deletion and per-account lockouts are not implemented. Use HTTPS and add abuse protection before inviting public users.

## Binary envelope

All integers and floats are little-endian. Header size is exactly 24 bytes.

| Offset | Size | Field |
| --- | ---: | --- |
| 0 | 4 | Magic: `NCR1` |
| 4 | 1 | Protocol version (`2`) |
| 5 | 1 | Message kind |
| 6 | 8 | Session ID |
| 14 | 8 | Sequence / server tick |
| 22 | 2 | Payload length |
| 24 | variable | Payload |

A datagram is rejected if the header is truncated, magic/version is wrong, payload length does not exactly match, or total size exceeds 1,200 bytes.

## Message kinds

| Kind | Direction | Payload |
| --- | --- | --- |
| 1 — Hello | Client → server | UTF-8 signed account ticket; session ID must be zero |
| 2 — Input | Client → server | Four finite f32 values: movement X/Y/Z and facing yaw in degrees |
| 3 — Heartbeat | Client → server | Empty |
| 4 — Disconnect | Client → server | Empty |
| 129 — Welcome | Server → client | Empty; assigned session ID is in header |
| 130 — Snapshot | Server → client | One or more 24-byte records: Player ID u64, position X/Y/Z f32, facing yaw f32 |
| 131 — AuthFailed | Server → client | Short UTF-8 reason such as invalid/expired ticket or server full |

The server binds an authenticated account ID to its active UDP session. One active realtime session per account is allowed. The server assigns a separate numeric session ID for packet routing.

## Authoritative simulation

1. Clients send movement intent and facing, never a claimed position.
2. The server applies input at a fixed 20 Hz cadence and normalizes vectors to prevent diagonal speed boosts.
3. Client input sequence numbers must increase monotonically.
4. The server owns player position and facing and emits batched snapshots to every connected peer.
5. A snapshot record is 24 bytes; a datagram carries up to 49 records (1,176-byte payload plus the 24-byte header), staying below the 1,200-byte limit.
6. Input is zeroed after 250 ms without a fresh input packet.
7. Sessions expire after 15 seconds without valid traffic.

## Unity client boundary

The Unity client includes account registration/login UI, signed-ticket authentication, UDP connection, movement/facing input, remote-player creation, interpolation, heartbeat and disconnect handling. The current server is one shared development world; it does not yet provide rooms/matchmaking, vehicle replication, combat replication, synchronized NPCs, mission-state replication, voice chat, anti-cheat, or persistent world state. A reachable deployed server and matching HTTP/UDP host/port configuration are still required before two devices can play together.

## Production gates

Before public deployment:
- Put account HTTP behind TLS and add per-IP/per-account rate limits, login throttling and abuse monitoring.
- Add a reviewed secure transport or packet authentication/encryption design for UDP, address validation/cookie challenge, replay protection and robust reconnect handling.
- Add authoritative vehicle, combat, health, inventory, mission and world-state replication.
- Add matchmaking/rooms, server discovery, persistence migrations, backups, observability and load tests.
- Do not expose `NEXTCRIME_AUTH_SECRET` or database files to the Unity client.