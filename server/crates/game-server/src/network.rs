use crate::auth::{verify_account_ticket, AuthenticatedIdentity};
use crate::{InputCommand, PlayerState, Vec3};
use std::collections::HashMap;
use std::io;
use std::net::SocketAddr;
use std::time::{Duration, Instant, SystemTime, UNIX_EPOCH};
use tokio::net::UdpSocket;
use tokio::time;

const MAGIC: &[u8; 4] = b"NCR1";
const PROTOCOL_VERSION: u8 = 2;
const HEADER_BYTES: usize = 24;
const MAX_DATAGRAM_BYTES: usize = 1200;
const MAX_SESSIONS: usize = 256;
const INPUT_BYTES: usize = 16;
const SNAPSHOT_BYTES: usize = 24;
const MAX_SNAPSHOT_RECORDS: usize = (MAX_DATAGRAM_BYTES - HEADER_BYTES) / SNAPSHOT_BYTES;
const TICK_INTERVAL: Duration = Duration::from_millis(50);
const INPUT_TIMEOUT: Duration = Duration::from_millis(250);
const SESSION_TIMEOUT: Duration = Duration::from_secs(15);
const MIN_INPUT_INTERVAL: Duration = Duration::from_millis(5);

const HELLO: u8 = 1;
const INPUT: u8 = 2;
const HEARTBEAT: u8 = 3;
const DISCONNECT: u8 = 4;
const WELCOME: u8 = 0x81;
const SNAPSHOT: u8 = 0x82;
const AUTH_FAILED: u8 = 0x83;

#[derive(Debug, PartialEq, Eq)]
struct Packet<'a> {
    kind: u8,
    session_id: u64,
    sequence: u64,
    payload: &'a [u8],
}

fn decode_packet(bytes: &[u8]) -> Option<Packet<'_>> {
    if bytes.len() < HEADER_BYTES || bytes.len() > MAX_DATAGRAM_BYTES {
        return None;
    }
    if &bytes[..4] != MAGIC || bytes[4] != PROTOCOL_VERSION {
        return None;
    }

    let kind = bytes[5];
    let session_id = u64::from_le_bytes(bytes[6..14].try_into().ok()?);
    let sequence = u64::from_le_bytes(bytes[14..22].try_into().ok()?);
    let payload_len = u16::from_le_bytes(bytes[22..24].try_into().ok()?) as usize;
    if HEADER_BYTES + payload_len != bytes.len() {
        return None;
    }

    Some(Packet {
        kind,
        session_id,
        sequence,
        payload: &bytes[HEADER_BYTES..],
    })
}

fn encode_packet(kind: u8, session_id: u64, sequence: u64, payload: &[u8]) -> Option<Vec<u8>> {
    if payload.len() > u16::MAX as usize || HEADER_BYTES + payload.len() > MAX_DATAGRAM_BYTES {
        return None;
    }

    let mut bytes = Vec::with_capacity(HEADER_BYTES + payload.len());
    bytes.extend_from_slice(MAGIC);
    bytes.push(PROTOCOL_VERSION);
    bytes.push(kind);
    bytes.extend_from_slice(&session_id.to_le_bytes());
    bytes.extend_from_slice(&sequence.to_le_bytes());
    bytes.extend_from_slice(&(payload.len() as u16).to_le_bytes());
    bytes.extend_from_slice(payload);
    Some(bytes)
}

#[derive(Debug)]
struct Session {
    id: u64,
    identity: AuthenticatedIdentity,
    player: PlayerState,
    latest_input: Vec3,
    latest_yaw: f32,
    last_client_sequence: Option<u64>,
    last_input_at: Instant,
    last_packet_at: Instant,
}

impl Session {
    fn new(id: u64, now: Instant, identity: AuthenticatedIdentity) -> Self {
        Self {
            id,
            identity,
            player: PlayerState::default(),
            latest_input: Vec3::ZERO,
            latest_yaw: 0.0,
            last_client_sequence: None,
            last_input_at: now,
            last_packet_at: now,
        }
    }
}

fn decode_movement(payload: &[u8]) -> Option<(Vec3, f32)> {
    if payload.len() != INPUT_BYTES {
        return None;
    }
    let x = f32::from_le_bytes(payload[0..4].try_into().ok()?);
    let y = f32::from_le_bytes(payload[4..8].try_into().ok()?);
    let z = f32::from_le_bytes(payload[8..12].try_into().ok()?);
    let yaw = f32::from_le_bytes(payload[12..16].try_into().ok()?);
    if !x.is_finite() || !y.is_finite() || !z.is_finite() || !yaw.is_finite() {
        return None;
    }
    Some((Vec3 { x, y, z }, yaw))
}

fn encode_snapshot(player_id: u64, position: Vec3, yaw: f32) -> [u8; SNAPSHOT_BYTES] {
    let mut payload = [0_u8; SNAPSHOT_BYTES];
    payload[..8].copy_from_slice(&player_id.to_le_bytes());
    payload[8..12].copy_from_slice(&position.x.to_le_bytes());
    payload[12..16].copy_from_slice(&position.y.to_le_bytes());
    payload[16..20].copy_from_slice(&position.z.to_le_bytes());
    payload[20..24].copy_from_slice(&yaw.to_le_bytes());
    payload
}

pub async fn run_udp() -> io::Result<()> {
    let address =
        std::env::var("NEXTCRIME_UDP_BIND").unwrap_or_else(|_| "127.0.0.1:9000".to_string());
    let secret = std::env::var("NEXTCRIME_AUTH_SECRET").map_err(|_| {
        io::Error::new(
            io::ErrorKind::InvalidInput,
            "NEXTCRIME_AUTH_SECRET is required",
        )
    })?;
    if secret.as_bytes().len() < 32 {
        return Err(io::Error::new(
            io::ErrorKind::InvalidInput,
            "NEXTCRIME_AUTH_SECRET must contain at least 32 bytes",
        ));
    }
    let socket = UdpSocket::bind(&address).await?;
    println!("NextCrime authenticated UDP endpoint listening on {address}");
    println!("Protocol v2: signed account ticket, movement and facing replication");
    run_udp_socket(socket, secret.as_bytes()).await
}

async fn run_udp_socket(socket: UdpSocket, auth_secret: &[u8]) -> io::Result<()> {
    let mut sessions: HashMap<SocketAddr, Session> = HashMap::new();
    let mut next_session_id = 1_u64;
    let mut receive_buffer = [0_u8; MAX_DATAGRAM_BYTES + 1];
    let mut ticker = time::interval(TICK_INTERVAL);
    let mut server_tick = 0_u64;

    loop {
        tokio::select! {
            received = socket.recv_from(&mut receive_buffer) => {
                let (length, peer) = received?;
                if length > MAX_DATAGRAM_BYTES {
                    continue;
                }
                let Some(packet) = decode_packet(&receive_buffer[..length]) else {
                    continue;
                };
                let now = Instant::now();

                match packet.kind {
                    HELLO if packet.session_id == 0 && !packet.payload.is_empty() => {
                        let Ok(ticket) = std::str::from_utf8(packet.payload) else {
                            let denied = encode_packet(AUTH_FAILED, 0, 0, b"invalid_ticket");
                            if let Some(response) = denied { let _ = socket.send_to(&response, peer).await; }
                            continue;
                        };
                        let now_unix = SystemTime::now()
                            .duration_since(UNIX_EPOCH)
                            .unwrap_or_default()
                            .as_secs();
                        let Some(identity) = verify_account_ticket(ticket, auth_secret, now_unix) else {
                            let denied = encode_packet(AUTH_FAILED, 0, 0, b"invalid_or_expired_ticket");
                            if let Some(response) = denied { let _ = socket.send_to(&response, peer).await; }
                            continue;
                        };

                        let existing_id = sessions.get(&peer)
                            .filter(|session| session.identity.account_id == identity.account_id)
                            .map(|session| session.id);
                        let session_id = if let Some(id) = existing_id {
                            id
                        } else {
                            // A device may hold only one active realtime session.
                            sessions.retain(|address, session| {
                                *address == peer || session.identity.account_id != identity.account_id
                            });
                            if sessions.len() >= MAX_SESSIONS {
                                let denied = encode_packet(AUTH_FAILED, 0, 0, b"server_full");
                                if let Some(response) = denied { let _ = socket.send_to(&response, peer).await; }
                                continue;
                            }
                            let id = next_session_id;
                            let Some(next_id) = next_session_id.checked_add(1) else {
                                eprintln!("session id space exhausted");
                                continue;
                            };
                            next_session_id = next_id;
                            println!("authenticated player {} ({})", identity.display_name, identity.account_id);
                            sessions.insert(peer, Session::new(id, now, identity));
                            id
                        };
                        if let Some(session) = sessions.get_mut(&peer) {
                            session.last_packet_at = now;
                        }
                        let response = encode_packet(WELCOME, session_id, 0, &[])
                            .expect("empty welcome packet is within protocol limits");
                        let _ = socket.send_to(&response, peer).await;
                    }
                    INPUT => {
                        let Some((movement, yaw)) = decode_movement(packet.payload) else {
                            continue;
                        };
                        let Some(session) = sessions.get_mut(&peer) else {
                            continue;
                        };
                        if packet.session_id != session.id {
                            continue;
                        }
                        if session.last_client_sequence.is_some_and(|last| packet.sequence <= last) {
                            continue;
                        }
                        if now.duration_since(session.last_input_at) < MIN_INPUT_INTERVAL {
                            continue;
                        }
                        session.last_client_sequence = Some(packet.sequence);
                        session.latest_input = movement;
                        session.latest_yaw = yaw;
                        session.last_input_at = now;
                        session.last_packet_at = now;
                    }
                    HEARTBEAT if packet.payload.is_empty() => {
                        if let Some(session) = sessions.get_mut(&peer) {
                            if packet.session_id == session.id {
                                session.last_packet_at = now;
                            }
                        }
                    }
                    DISCONNECT
                        if packet.payload.is_empty()
                            && sessions.get(&peer).is_some_and(|session| packet.session_id == session.id) =>
                    {
                        sessions.remove(&peer);
                    }
                    _ => {}
                }
            }
            _ = ticker.tick() => {
                let now = Instant::now();
                server_tick = server_tick.wrapping_add(1);
                sessions.retain(|_, session| now.duration_since(session.last_packet_at) <= SESSION_TIMEOUT);

                let mut world_snapshot = Vec::with_capacity(sessions.len());
                for session in sessions.values_mut() {
                    if now.duration_since(session.last_input_at) > INPUT_TIMEOUT {
                        session.latest_input = Vec3::ZERO;
                    }
                    let command = InputCommand {
                        sequence: server_tick,
                        movement: session.latest_input,
                        yaw: session.latest_yaw,
                    };
                    if session.player.apply_input(command).is_ok() {
                        world_snapshot.push((session.id, session.player.position, session.player.yaw));
                    }
                }

                // Pack multiple player records into each UDP datagram. This keeps
                // snapshots below the 1,200-byte protocol ceiling and avoids one
                // packet per player per recipient.
                for (recipient, recipient_session) in sessions.iter() {
                    for chunk in world_snapshot.chunks(MAX_SNAPSHOT_RECORDS) {
                        let mut payload = Vec::with_capacity(chunk.len() * SNAPSHOT_BYTES);
                        for (player_id, position, yaw) in chunk {
                            payload.extend_from_slice(&encode_snapshot(*player_id, *position, *yaw));
                        }
                        if let Some(packet) =
                            encode_packet(SNAPSHOT, recipient_session.id, server_tick, &payload)
                        {
                            let _ = socket.send_to(&packet, recipient).await;
                        }
                    }
                }
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[tokio::test]
    async fn two_clients_receive_server_authoritative_snapshots() {
        let server_socket = UdpSocket::bind("127.0.0.1:0").await.unwrap();
        let server_address = server_socket.local_addr().unwrap();
        const TEST_SECRET: &[u8] = b"nextcrime-network-test-secret-32-bytes";
        let server_task = tokio::spawn(run_udp_socket(server_socket, TEST_SECRET));

        let client_a = UdpSocket::bind("127.0.0.1:0").await.unwrap();
        let client_b = UdpSocket::bind("127.0.0.1:0").await.unwrap();
        let ticket_a =
            crate::auth::issue_account_ticket("0123456789abcdef", "PlayerA", TEST_SECRET).unwrap();
        let ticket_b =
            crate::auth::issue_account_ticket("fedcba9876543210", "PlayerB", TEST_SECRET).unwrap();
        let hello_a = encode_packet(HELLO, 0, 0, ticket_a.as_bytes()).unwrap();
        let hello_b = encode_packet(HELLO, 0, 0, ticket_b.as_bytes()).unwrap();
        let mut buffer = [0_u8; MAX_DATAGRAM_BYTES + 1];

        client_a.send_to(&hello_a, server_address).await.unwrap();
        let (length, _) = time::timeout(Duration::from_secs(1), client_a.recv_from(&mut buffer))
            .await
            .unwrap()
            .unwrap();
        let welcome_a = decode_packet(&buffer[..length]).unwrap();
        assert_eq!(welcome_a.kind, WELCOME);
        let player_a_id = welcome_a.session_id;

        client_b.send_to(&hello_b, server_address).await.unwrap();
        let (length, _) = time::timeout(Duration::from_secs(1), client_b.recv_from(&mut buffer))
            .await
            .unwrap()
            .unwrap();
        let welcome_b = decode_packet(&buffer[..length]).unwrap();
        assert_eq!(welcome_b.kind, WELCOME);
        assert_ne!(welcome_b.session_id, player_a_id);

        time::sleep(Duration::from_millis(10)).await;
        let movement = Vec3 {
            x: 1.0,
            y: 0.0,
            z: 0.0,
        };
        let mut payload = Vec::with_capacity(INPUT_BYTES);
        payload.extend_from_slice(&movement.x.to_le_bytes());
        payload.extend_from_slice(&movement.y.to_le_bytes());
        payload.extend_from_slice(&movement.z.to_le_bytes());
        payload.extend_from_slice(&0.0_f32.to_le_bytes());
        let input = encode_packet(INPUT, player_a_id, 1, &payload).unwrap();
        client_a.send_to(&input, server_address).await.unwrap();

        let deadline = Instant::now() + Duration::from_secs(2);
        let mut observed_authoritative_movement = false;
        while Instant::now() < deadline {
            let remaining = deadline.duration_since(Instant::now());
            let (length, _) = time::timeout(remaining, client_b.recv_from(&mut buffer))
                .await
                .unwrap()
                .unwrap();
            let Some(snapshot) = decode_packet(&buffer[..length]) else {
                continue;
            };
            let (records, remainder) = snapshot.payload.as_chunks::<SNAPSHOT_BYTES>();
            if snapshot.kind != SNAPSHOT || records.is_empty() || !remainder.is_empty() {
                continue;
            }
            for record in records {
                let player_id = u64::from_le_bytes(record[..8].try_into().unwrap());
                let x = f32::from_le_bytes(record[8..12].try_into().unwrap());
                if player_id == player_a_id && x > 0.0 {
                    observed_authoritative_movement = true;
                    break;
                }
            }
            if observed_authoritative_movement {
                break;
            }
        }

        server_task.abort();
        let _ = server_task.await;
        assert!(
            observed_authoritative_movement,
            "second client did not receive player A's moved snapshot"
        );
    }

    #[test]
    fn packet_round_trip_preserves_header_and_payload() {
        let payload = [1_u8, 2, 3];
        let encoded = encode_packet(INPUT, 42, 7, &payload).unwrap();
        let decoded = decode_packet(&encoded).unwrap();
        assert_eq!(decoded.kind, INPUT);
        assert_eq!(decoded.session_id, 42);
        assert_eq!(decoded.sequence, 7);
        assert_eq!(decoded.payload, payload);
    }

    #[test]
    fn packet_rejects_wrong_magic_version_and_length() {
        let mut encoded = encode_packet(HELLO, 0, 0, &[]).unwrap();
        encoded[0] = b'X';
        assert!(decode_packet(&encoded).is_none());

        let mut encoded = encode_packet(HELLO, 0, 0, &[]).unwrap();
        encoded[4] = 99;
        assert!(decode_packet(&encoded).is_none());

        let mut encoded = encode_packet(HELLO, 0, 0, &[]).unwrap();
        encoded[23] = 1;
        assert!(decode_packet(&encoded).is_none());
    }

    #[test]
    fn packet_rejects_oversized_datagrams() {
        let bytes = vec![0_u8; MAX_DATAGRAM_BYTES + 1];
        assert!(decode_packet(&bytes).is_none());
    }

    #[test]
    fn movement_decoder_rejects_non_finite_values() {
        let payload = [
            f32::NAN.to_le_bytes(),
            0.0_f32.to_le_bytes(),
            0.0_f32.to_le_bytes(),
            0.0_f32.to_le_bytes(),
        ]
        .concat();
        assert!(decode_movement(&payload).is_none());
    }

    #[test]
    fn snapshot_batch_respects_datagram_limit() {
        assert_eq!(MAX_SNAPSHOT_RECORDS, 49);
        let max_payload = vec![0_u8; MAX_SNAPSHOT_RECORDS * SNAPSHOT_BYTES];
        let oversized_payload = vec![0_u8; (MAX_SNAPSHOT_RECORDS + 1) * SNAPSHOT_BYTES];
        assert!(encode_packet(SNAPSHOT, 1, 1, &max_payload).is_some());
        assert!(encode_packet(SNAPSHOT, 1, 1, &oversized_payload).is_none());
    }

    #[test]
    fn snapshot_contains_player_id_and_position() {
        let payload = encode_snapshot(
            9,
            Vec3 {
                x: 1.0,
                y: 2.0,
                z: 3.0,
            },
            90.0,
        );
        assert_eq!(u64::from_le_bytes(payload[..8].try_into().unwrap()), 9);
        assert_eq!(f32::from_le_bytes(payload[8..12].try_into().unwrap()), 1.0);
        assert_eq!(f32::from_le_bytes(payload[12..16].try_into().unwrap()), 2.0);
        assert_eq!(f32::from_le_bytes(payload[16..20].try_into().unwrap()), 3.0);
        assert_eq!(
            f32::from_le_bytes(payload[20..24].try_into().unwrap()),
            90.0
        );
    }
}
