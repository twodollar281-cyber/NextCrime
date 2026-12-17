use std::io::{Read, Write};
use std::net::{TcpListener, TcpStream};

pub use nextcrime_server::{InputCommand, PlayerState, Vec3};

mod network;

fn response_for(path: &str) -> (&'static str, &'static str) {
    match path {
        "/" => (
            "200 OK",
            r#"{"service":"nextcrime-server","stage":"multiplayer-prototype","udp":true}"#,
        ),
        "/health" => ("200 OK", r#"{"status":"ok"}"#),
        _ => ("404 Not Found", r#"{"error":"not_found"}"#),
    }
}

fn handle(mut stream: TcpStream) -> std::io::Result<()> {
    let mut buffer = [0_u8; 4096];
    let count = stream.read(&mut buffer)?;
    let request = String::from_utf8_lossy(&buffer[..count]);
    let path = request
        .lines()
        .next()
        .and_then(|line| line.split_whitespace().nth(1))
        .unwrap_or("/");
    let (status, body) = response_for(path);
    write!(
        stream,
        "HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {}\r\nConnection: close\r\n\r\n{body}",
        body.len()
    )?;
    stream.flush()
}

fn run_http() -> std::io::Result<()> {
    let address = std::env::var("NEXTCRIME_BIND").unwrap_or_else(|_| "127.0.0.1:8080".to_string());
    let listener = TcpListener::bind(&address)?;
    println!("NextCrime health endpoint listening on http://{address}");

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
    fn root_identifies_multiplayer_prototype() {
        let (status, body) = response_for("/");
        assert_eq!(status, "200 OK");
        assert!(body.contains("multiplayer-prototype"));
        assert!(body.contains("udp"));
    }
}
