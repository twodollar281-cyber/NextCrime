use std::io::{BufRead, BufReader, Read, Write};
use std::collections::{HashMap, VecDeque};
use std::net::{IpAddr, TcpListener, TcpStream};
use std::sync::{Mutex, OnceLock};
use std::time::{Duration, Instant};

pub use nextcrime_server::{InputCommand, PlayerState, Vec3};

mod auth;
mod network;

#[derive(serde::Deserialize)]
struct AccountAuthRequest {
    username: String,
    password: String,
}

fn response_for(path: &str) -> (&'static str, &'static str) {
    match path {
        "/" => (
            "200 OK",
            r#"{"service":"nextcrime-server","stage":"authenticated-multiplayer-prototype","udp":true}"#,
        ),
        "/health" => ("200 OK", r#"{"status":"ok"}"#),
        _ => ("404 Not Found", r#"{"error":"not_found"}"#),
    }
}

fn json_response(status: &'static str, body: String) -> (String, String) {
    (status.to_owned(), body)
}

fn account_auth_response(body: &[u8], register: bool) -> (String, String) {
    let request: AccountAuthRequest = match serde_json::from_slice(body) {
        Ok(value) => value,
        Err(_) => {
            return json_response(
                "400 Bad Request",
                serde_json::json!({"error":"invalid_json"}).to_string(),
            );
        }
    };
    let secret = match std::env::var("NEXTCRIME_AUTH_SECRET") {
        Ok(value) if value.as_bytes().len() >= 32 => value,
        _ => {
            return json_response(
                "503 Service Unavailable",
                serde_json::json!({"error":"authentication_not_configured"}).to_string(),
            );
        }
    };
    let result = if register {
        auth::register_account(&request.username, &request.password, secret.as_bytes())
    } else {
        auth::login_account(&request.username, &request.password, secret.as_bytes())
    };
    match result {
        Ok((token, account_id)) => json_response(
            "200 OK",
            serde_json::json!({
                "token": token,
                "playerId": account_id,
                "displayName": request.username,
                "expiresInSeconds": 86400
            })
            .to_string(),
        ),
        Err(message) if message == "invalid_username_or_password" => json_response(
            "401 Unauthorized",
            serde_json::json!({"error":message}).to_string(),
        ),
        Err(message) if message == "username_already_taken" => json_response(
            "409 Conflict",
            serde_json::json!({"error":message}).to_string(),
        ),
        Err(message) => json_response(
            "400 Bad Request",
            serde_json::json!({"error":message}).to_string(),
        ),
    }
}

fn allow_auth_attempt(address: IpAddr) -> bool {
    static ATTEMPTS: OnceLock<Mutex<HashMap<IpAddr, VecDeque<Instant>>>> = OnceLock::new();
    let limiter = ATTEMPTS.get_or_init(|| Mutex::new(HashMap::new()));
    let Ok(mut attempts) = limiter.lock() else {
        return false;
    };
    let now = Instant::now();
    let history = attempts.entry(address).or_default();
    while history
        .front()
        .is_some_and(|time| now.duration_since(*time) > Duration::from_secs(60))
    {
        history.pop_front();
    }
    if history.len() >= 10 {
        return false;
    }
    history.push_back(now);
    if attempts.len() > 4096 {
        attempts.retain(|_, recent| {
            recent
                .back()
                .is_some_and(|time| now.duration_since(*time) <= Duration::from_secs(60))
        });
    }
    true
}

fn write_response(stream: &mut TcpStream, status: &str, body: &str) -> std::io::Result<()> {
    write!(
        stream,
        "HTTP/1.1 {status}\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n{body}",
        body.len()
    )?;
    stream.flush()
}

fn handle(mut stream: TcpStream) -> std::io::Result<()> {
    let mut reader = BufReader::new(stream.try_clone()?);
    let mut request_line = String::new();
    reader.read_line(&mut request_line)?;
    let mut request_parts = request_line.split_whitespace();
    let method = request_parts.next().unwrap_or("");
    let path = request_parts.next().unwrap_or("/");
    let mut content_length = 0usize;
    let mut forwarded_for: Option<IpAddr> = None;
    loop {
        let mut line = String::new();
        if reader.read_line(&mut line)? == 0 || line == "\r\n" || line == "\n" {
            break;
        }
        if let Some((name, value)) = line.split_once(':') {
            if name.eq_ignore_ascii_case("content-length") {
                content_length = value.trim().parse().unwrap_or(usize::MAX);
            } else if name.eq_ignore_ascii_case("x-forwarded-for") {
                forwarded_for = value
                    .split(',')
                    .next()
                    .and_then(|candidate| candidate.trim().parse::<IpAddr>().ok());
            }
        }
    }
    if content_length > 2048 {
        return write_response(
            &mut stream,
            "413 Payload Too Large",
            r#"{"error":"request_too_large"}"#,
        );
    }
    let mut body = vec![0u8; content_length];
    if content_length > 0 {
        if reader.read_exact(&mut body).is_err() {
            return write_response(
                &mut stream,
                "400 Bad Request",
                r#"{"error":"incomplete_body"}"#,
            );
        }
    }

    if method == "POST" && (path == "/auth/register" || path == "/auth/login") {
        let peer_ip = stream.peer_addr()?.ip();
        let trust_proxy = std::env::var("NEXTCRIME_TRUST_PROXY")
            .map(|value| value.eq_ignore_ascii_case("true"))
            .unwrap_or(false);
        let rate_limit_ip = if trust_proxy {
            forwarded_for.unwrap_or(peer_ip)
        } else {
            peer_ip
        };
        if !allow_auth_attempt(rate_limit_ip) {
            return write_response(
                &mut stream,
                "429 Too Many Requests",
                r#"{"error":"too_many_attempts"}"#,
            );
        }
        let (status, response) = account_auth_response(&body, path == "/auth/register");
        return write_response(&mut stream, &status, &response);
    }
    if method != "GET" && method != "HEAD" {
        return write_response(
            &mut stream,
            "405 Method Not Allowed",
            r#"{"error":"method_not_allowed"}"#,
        );
    }
    let (status, response) = response_for(path);
    write_response(&mut stream, status, response)
}

fn run_http() -> std::io::Result<()> {
    let address = std::env::var("NEXTCRIME_BIND").unwrap_or_else(|_| "127.0.0.1:8080".to_string());
    let listener = TcpListener::bind(&address)?;
    println!("NextCrime HTTP endpoint listening on http://{address}");
    println!("Account endpoints: POST /auth/register and POST /auth/login (place behind HTTPS before public use)");

    for incoming in listener.incoming() {
        match incoming {
            Ok(stream) => {
                if let Err(error) = handle(stream) {
                    eprintln!("HTTP request failed: {error}");
                }
            }
            Err(error) => eprintln!("HTTP connection failed: {error}"),
        }
    }
    Ok(())
}

#[tokio::main]
async fn main() -> std::io::Result<()> {
    let _http_task = tokio::task::spawn_blocking(|| {
        if let Err(error) = run_http() {
            eprintln!("HTTP server stopped: {error}");
        }
    });
    network::run_udp().await
}

#[cfg(test)]
mod tests {
    use super::response_for;

    #[test]
    fn health_endpoint_is_ok() {
        assert_eq!(response_for("/health"), ("200 OK", r#"{"status":"ok"}"#));
    }

    #[test]
    fn unknown_paths_are_not_found() {
        assert_eq!(response_for("/missing").0, "404 Not Found");
    }

    #[test]
    fn root_identifies_authenticated_multiplayer_prototype() {
        let (status, body) = response_for("/");
        assert_eq!(status, "200 OK");
        assert!(body.contains("authenticated-multiplayer-prototype"));
        assert!(body.contains("udp"));
    }
}
