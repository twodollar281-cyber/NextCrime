use argon2::{
    password_hash::{PasswordHash, PasswordHasher, PasswordVerifier, SaltString},
    Argon2,
};
use hmac::{Hmac, Mac};
use rand_core::OsRng;
use rusqlite::{params, Connection, OptionalExtension};
use sha2::Sha256;
use std::path::PathBuf;
use std::time::{SystemTime, UNIX_EPOCH};

type HmacSha256 = Hmac<Sha256>;
const TOKEN_LIFETIME_SECONDS: u64 = 24 * 60 * 60;

#[derive(Clone, Debug, PartialEq, Eq)]
pub struct AuthenticatedIdentity {
    pub account_id: String,
    pub display_name: String,
    pub expires_at: u64,
}

fn valid_account_id(value: &str) -> bool {
    (16..=64).contains(&value.len())
        && value
            .bytes()
            .all(|b| b.is_ascii_alphanumeric() || b == b'-')
}

fn valid_display_name(value: &str) -> bool {
    (3..=24).contains(&value.len())
        && value
            .bytes()
            .all(|b| b.is_ascii_alphanumeric() || b == b'_' || b == b'-')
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
    if value.len() != 64 || !value.len().is_multiple_of(2) {
        return None;
    }
    let mut bytes = Vec::with_capacity(value.len() / 2);
    for pair in value.as_bytes().chunks(2) {
        let high = (pair[0] as char).to_digit(16)?;
        let low = (pair[1] as char).to_digit(16)?;
        bytes.push(((high << 4) | low) as u8);
    }
    Some(bytes)
}

/// Issues a short-lived server-signed guest ticket. The ticket is only an
/// authenticated transport identity; it is not a recoverable password account.
pub fn issue_account_ticket(
    account_id: &str,
    display_name: &str,
    secret: &[u8],
) -> Result<String, &'static str> {
    if !valid_account_id(account_id) {
        return Err("account_id must be 16-64 ASCII letters, digits or hyphens");
    }
    if !valid_display_name(display_name) {
        return Err("display_name must be 3-24 ASCII letters, digits, underscores or hyphens");
    }
    let expires_at = unix_time()?.saturating_add(TOKEN_LIFETIME_SECONDS);
    issue_account_ticket_at(account_id, display_name, expires_at, secret)
}

fn issue_account_ticket_at(
    account_id: &str,
    display_name: &str,
    expires_at: u64,
    secret: &[u8],
) -> Result<String, &'static str> {
    if !valid_account_id(account_id) {
        return Err("account_id must be 16-64 ASCII letters, digits or hyphens");
    }
    if !valid_display_name(display_name) {
        return Err("display_name must be 3-24 ASCII letters, digits, underscores or hyphens");
    }
    let payload = format!("nc1|{account_id}|{display_name}|{expires_at}");
    let signature = signature(&payload, secret)?;
    Ok(format!("{payload}|{}", to_hex(&signature)))
}

pub fn verify_account_ticket(
    ticket: &str,
    secret: &[u8],
    now: u64,
) -> Option<AuthenticatedIdentity> {
    if ticket.len() > 512 {
        return None;
    }
    let mut fields = ticket.split('|');
    if fields.next()? != "nc1" {
        return None;
    }
    let account_id = fields.next()?;
    let display_name = fields.next()?;
    let expires_text = fields.next()?;
    let supplied_signature = from_hex(fields.next()?)?;
    if fields.next().is_some() || !valid_account_id(account_id) || !valid_display_name(display_name)
    {
        return None;
    }
    let expires_at = expires_text.parse::<u64>().ok()?;
    if expires_at <= now || expires_at > now.saturating_add(TOKEN_LIFETIME_SECONDS + 60) {
        return None;
    }
    let payload = format!("nc1|{account_id}|{display_name}|{expires_at}");
    let mut mac = HmacSha256::new_from_slice(secret).ok()?;
    mac.update(payload.as_bytes());
    mac.verify_slice(&supplied_signature).ok()?;
    Some(AuthenticatedIdentity {
        account_id: account_id.to_owned(),
        display_name: display_name.to_owned(),
        expires_at,
    })
}

fn database_path() -> PathBuf {
    std::env::var_os("NEXTCRIME_DB_PATH")
        .map(PathBuf::from)
        .unwrap_or_else(|| PathBuf::from("nextcrime.sqlite3"))
}

fn open_account_database() -> Result<Connection, String> {
    let path = database_path();
    if let Some(parent) = path.parent() {
        if !parent.as_os_str().is_empty() {
            std::fs::create_dir_all(parent)
                .map_err(|error| format!("database directory: {error}"))?;
        }
    }
    let connection = Connection::open(path).map_err(|error| format!("database open: {error}"))?;
    connection
        .execute_batch(
            "PRAGMA journal_mode=WAL;
         PRAGMA foreign_keys=ON;
         CREATE TABLE IF NOT EXISTS accounts (
             account_id TEXT PRIMARY KEY NOT NULL,
             username TEXT NOT NULL COLLATE NOCASE UNIQUE,
             password_hash TEXT NOT NULL,
             created_at INTEGER NOT NULL
         );",
        )
        .map_err(|error| format!("database schema: {error}"))?;
    Ok(connection)
}

fn valid_password(password: &str) -> bool {
    (10..=128).contains(&password.len()) && password.bytes().all(|byte| !byte.is_ascii_control())
}

/// Creates a persistent username/password account and returns its signed realtime ticket.
pub fn register_account(
    username: &str,
    password: &str,
    secret: &[u8],
) -> Result<(String, String), String> {
    if !valid_display_name(username) {
        return Err("username must be 3-24 ASCII letters, digits, underscores or hyphens".into());
    }
    if !valid_password(password) {
        return Err("password must be 10-128 characters and contain no control characters".into());
    }
    if secret.len() < 32 {
        return Err("server authentication secret is not configured".into());
    }
    let salt = SaltString::generate(&mut OsRng);
    let password_hash = Argon2::default()
        .hash_password(password.as_bytes(), &salt)
        .map_err(|_| "password hashing failed".to_string())?
        .to_string();
    let account_id = uuid::Uuid::new_v4().simple().to_string();
    let connection = open_account_database()?;
    let created_at = unix_time().map_err(str::to_owned)? as i64;
    connection.execute(
        "INSERT INTO accounts(account_id, username, password_hash, created_at) VALUES (?1, ?2, ?3, ?4)",
        params![account_id, username, password_hash, created_at],
    ).map_err(|error| {
        if error.to_string().to_lowercase().contains("unique") {
            "username_already_taken".to_string()
        } else {
            format!("account database write: {error}")
        }
    })?;
    let ticket = issue_account_ticket(&account_id, username, secret).map_err(str::to_owned)?;
    Ok((ticket, account_id))
}

/// Verifies the stored Argon2 password hash and issues a fresh 24-hour ticket.
pub fn login_account(
    username: &str,
    password: &str,
    secret: &[u8],
) -> Result<(String, String), String> {
    if !valid_display_name(username) || !valid_password(password) {
        return Err("invalid_username_or_password".into());
    }
    if secret.len() < 32 {
        return Err("server authentication secret is not configured".into());
    }
    let connection = open_account_database()?;
    let row: Option<(String, String)> = connection
        .query_row(
            "SELECT account_id, password_hash FROM accounts WHERE username = ?1 COLLATE NOCASE",
            params![username],
            |row| Ok((row.get(0)?, row.get(1)?)),
        )
        .optional()
        .map_err(|error| format!("account database read: {error}"))?;
    let Some((account_id, encoded_hash)) = row else {
        return Err("invalid_username_or_password".into());
    };
    let parsed_hash = PasswordHash::new(&encoded_hash)
        .map_err(|_| "stored password hash is invalid".to_string())?;
    if Argon2::default()
        .verify_password(password.as_bytes(), &parsed_hash)
        .is_err()
    {
        return Err("invalid_username_or_password".into());
    }
    let ticket = issue_account_ticket(&account_id, username, secret).map_err(str::to_owned)?;
    Ok((ticket, account_id))
}

#[cfg(test)]
mod tests {
    use super::*;

    const TEST_SECRET: &[u8] = b"nextcrime-test-auth-secret-at-least-32-bytes";

    #[test]
    fn signed_ticket_round_trips_and_exposes_identity() {
        let token =
            issue_account_ticket_at("0123456789abcdef", "Rafi_01", 50_000, TEST_SECRET).unwrap();
        let identity = verify_account_ticket(&token, TEST_SECRET, 49_000).unwrap();
        assert_eq!(identity.account_id, "0123456789abcdef");
        assert_eq!(identity.display_name, "Rafi_01");
        assert_eq!(identity.expires_at, 50_000);
    }

    #[test]
    fn ticket_rejects_modified_claims_and_wrong_secret() {
        let token =
            issue_account_ticket_at("0123456789abcdef", "Rafi_01", 50_000, TEST_SECRET).unwrap();
        let changed = token.replace("Rafi_01", "Kamran");
        assert!(verify_account_ticket(&changed, TEST_SECRET, 49_000).is_none());
        assert!(
            verify_account_ticket(&token, b"a different secret with enough bytes", 49_000)
                .is_none()
        );
    }

    #[test]
    fn ticket_rejects_expired_or_malformed_identity() {
        let expired =
            issue_account_ticket_at("0123456789abcdef", "Rafi_01", 100, TEST_SECRET).unwrap();
        assert!(verify_account_ticket(&expired, TEST_SECRET, 100).is_none());
        assert!(issue_account_ticket_at("bad", "Rafi", 500, TEST_SECRET).is_err());
        assert!(issue_account_ticket_at("0123456789abcdef", "x", 500, TEST_SECRET).is_err());
    }

    #[test]
    fn ticket_requires_a_long_secret() {
        assert!(issue_account_ticket_at("0123456789abcdef", "Rafi_01", 50_000, b"short").is_err());
    }
    #[test]
    fn persistent_account_register_login_and_password_validation() {
        let directory = tempfile::tempdir().unwrap();
        let database = directory.path().join("accounts.sqlite3");
        std::env::set_var("NEXTCRIME_DB_PATH", &database);

        let password = "CorrectHorseBatteryStaple1!";
        let (registration_ticket, account_id) =
            register_account("Rafi_Account", password, TEST_SECRET).unwrap();
        let registration_identity =
            verify_account_ticket(&registration_ticket, TEST_SECRET, unix_time().unwrap()).unwrap();
        assert_eq!(registration_identity.account_id, account_id);

        let (login_ticket, login_id) =
            login_account("rafi_account", password, TEST_SECRET).unwrap();
        assert_eq!(login_id, account_id);
        let login_identity =
            verify_account_ticket(&login_ticket, TEST_SECRET, unix_time().unwrap()).unwrap();
        assert_eq!(login_identity.display_name, "rafi_account");

        assert_eq!(
            login_account("Rafi_Account", "wrong-password-123", TEST_SECRET).unwrap_err(),
            "invalid_username_or_password"
        );
        assert_eq!(
            register_account("RAFI_ACCOUNT", password, TEST_SECRET).unwrap_err(),
            "username_already_taken"
        );
        assert!(register_account("ab", password, TEST_SECRET).is_err());
        assert!(register_account("NewPlayer", "short", TEST_SECRET).is_err());

        std::env::remove_var("NEXTCRIME_DB_PATH");
    }
}
