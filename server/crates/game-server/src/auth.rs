use hmac::{Hmac, Mac};
use sha2::Sha256;
use std::time::{SystemTime, UNIX_EPOCH};

type HmacSha256 = Hmac<Sha256>;
const TOKEN_LIFETIME_SECONDS: u64 = 24 * 60 * 60;

#[derive(Clone, Debug, PartialEq, Eq)]
pub struct GuestIdentity {
    pub device_id: String,
    pub display_name: String,
    pub expires_at: u64,
}

fn valid_device_id(value: &str) -> bool {
    (16..=64).contains(&value.len())
        && value.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'-')
}

fn valid_display_name(value: &str) -> bool {
    (3..=24).contains(&value.len())
        && value.bytes().all(|b| b.is_ascii_alphanumeric() || b == b'_' || b == b'-')
}

fn unix_time() -> Result<u64, &'static str> {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|value| value.as_secs())
        .map_err(|_| "system clock is before Unix epoch")
}

fn signature(payload: &str, secret: &[u8]) -> Result<Vec<u8>, &'static str> {
    if secret.len() < 32 {
        return Err("NEXTCRIME_AUTH_SECRET must contain at least 32 bytes");
    }
    let mut mac = HmacSha256::new_from_slice(secret).map_err(|_| "invalid signing key")?;
    mac.update(payload.as_bytes());
    Ok(mac.finalize().into_bytes().to_vec())
}

fn to_hex(bytes: &[u8]) -> String {
    const HEX: &[u8; 16] = b"0123456789abcdef";
    let mut result = String::with_capacity(bytes.len() * 2);
    for byte in bytes {
        result.push(HEX[(byte >> 4) as usize] as char);
        result.push(HEX[(byte & 0x0f) as usize] as char);
    }
    result
}

fn from_hex(value: &str) -> Option<Vec<u8>> {
    if value.len() != 64 || value.len() % 2 != 0 {
        return None;
    }
    let mut bytes = Vec::with_capacity(value.len() / 2);
    for pair in value.as_bytes().chunks_exact(2) {
        let high = (pair[0] as char).to_digit(16)?;
        let low = (pair[1] as char).to_digit(16)?;
        bytes.push(((high << 4) | low) as u8);
    }
    Some(bytes)
}

/// Issues a short-lived server-signed guest ticket. The ticket is only an
/// authenticated transport identity; it is not a recoverable password account.
pub fn issue_guest_ticket(
    device_id: &str,
    display_name: &str,
    secret: &[u8],
) -> Result<String, &'static str> {
    if !valid_device_id(device_id) {
        return Err("device_id must be 16-64 ASCII letters, digits or hyphens");
    }
    if !valid_display_name(display_name) {
        return Err("display_name must be 3-24 ASCII letters, digits, underscores or hyphens");
    }
    let expires_at = unix_time()?.saturating_add(TOKEN_LIFETIME_SECONDS);
    issue_guest_ticket_at(device_id, display_name, expires_at, secret)
}

fn issue_guest_ticket_at(
    device_id: &str,
    display_name: &str,
    expires_at: u64,
    secret: &[u8],
) -> Result<String, &'static str> {
    let payload = format!("nc1|{device_id}|{display_name}|{expires_at}");
    let signature = signature(&payload, secret)?;
    Ok(format!("{payload}|{}", to_hex(&signature)))
}

pub fn verify_guest_ticket(ticket: &str, secret: &[u8], now: u64) -> Option<GuestIdentity> {
    if ticket.len() > 512 {
        return None;
    }
    let mut fields = ticket.split('|');
    if fields.next()? != "nc1" {
        return None;
    }
    let device_id = fields.next()?;
    let display_name = fields.next()?;
    let expires_text = fields.next()?;
    let supplied_signature = from_hex(fields.next()?)?;
    if fields.next().is_some() || !valid_device_id(device_id) || !valid_display_name(display_name) {
        return None;
    }
    let expires_at = expires_text.parse::<u64>().ok()?;
    if expires_at <= now || expires_at > now.saturating_add(TOKEN_LIFETIME_SECONDS + 60) {
        return None;
    }
    let payload = format!("nc1|{device_id}|{display_name}|{expires_at}");
    let mut mac = HmacSha256::new_from_slice(secret).ok()?;
    mac.update(payload.as_bytes());
    mac.verify_slice(&supplied_signature).ok()?;
    Some(GuestIdentity {
        device_id: device_id.to_owned(),
        display_name: display_name.to_owned(),
        expires_at,
    })
}

#[cfg(test)]
mod tests {
    use super::*;

    const TEST_SECRET: &[u8] = b"nextcrime-test-auth-secret-at-least-32-bytes";

    #[test]
    fn signed_ticket_round_trips_and_exposes_identity() {
        let token = issue_guest_ticket_at("0123456789abcdef", "Rafi_01", 50_000, TEST_SECRET).unwrap();
        let identity = verify_guest_ticket(&token, TEST_SECRET, 49_000).unwrap();
        assert_eq!(identity.device_id, "0123456789abcdef");
        assert_eq!(identity.display_name, "Rafi_01");
        assert_eq!(identity.expires_at, 50_000);
    }

    #[test]
    fn ticket_rejects_modified_claims_and_wrong_secret() {
        let token = issue_guest_ticket_at("0123456789abcdef", "Rafi_01", 50_000, TEST_SECRET).unwrap();
        let changed = token.replace("Rafi_01", "Kamran");
        assert!(verify_guest_ticket(&changed, TEST_SECRET, 49_000).is_none());
        assert!(verify_guest_ticket(&token, b"a different secret with enough bytes", 49_000).is_none());
    }

    #[test]
    fn ticket_rejects_expired_or_malformed_identity() {
        let expired = issue_guest_ticket_at("0123456789abcdef", "Rafi_01", 100, TEST_SECRET).unwrap();
        assert!(verify_guest_ticket(&expired, TEST_SECRET, 100).is_none());
        assert!(issue_guest_ticket_at("bad", "Rafi", 500, TEST_SECRET).is_err());
    }

    #[test]
    fn ticket_requires_a_long_secret() {
        assert!(issue_guest_ticket_at("0123456789abcdef", "Rafi_01", 50_000, b"short").is_err());
    }
}