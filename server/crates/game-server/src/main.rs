use std::io::{BufRead, BufReader, Read, Write};
use std::net::{TcpListener, TcpStream};

pub use nextcrime_server::{InputCommand, PlayerState, Vec3};

mod auth;
mod network;

#[derive(serde::Deserialize)]
struct GuestAuthRequest {
    device_id: String,
    display_name: String,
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

fn guest_auth_response(body: &[u8]) -> (String, String) {
    let request: GuestAuthRequest = match serde_json::from_slice(body) {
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
    match auth::issue_guest_ticket(
        &request.device_id,
        &request.display_name,
        secret.as_bytes(),
    ) {
        Ok(token) => json_response(
            "200 OK",
            serde_json::json!({
                "token": token,
                "playerId": request.device_id,
                "displayName": request.display_name,
                "expiresInSeconds": 86400
            })
            .to_string(),
        ),
        Err(message) => json_response(
            "400 Bad Request",
            serde_json::json!({"error":"invalid_identity","message":message}).to_string(),
        ),
    }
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
    loop {
        let mut line = String::new();
        if reader.read_line(&mut line)? == 0 || line == "\r\n" || line == "\n" {
            break;
        }
        if let Some((name, value)) = line.split_once(':') {
            if name.eq_ignore_ascii_case("content-length") {
                content_length = value.trim().parse().unwrap_or(usize::MAX);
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

    if method == "POST" && path == "/auth/guest" {
        let (status, response) = guest_auth_response(&body);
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
    println!("Guest ticket endpoint: POST /auth/guest (place behind HTTPS before public use)");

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
