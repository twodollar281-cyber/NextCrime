# NextCrime dedicated server deployment

This is a **development deployment path** for the current authenticated movement prototype.
It does not turn the current protocol into a production GTA-style multiplayer service.

## Requirements

- A Linux host with Docker Engine and the Docker Compose plugin.
- A public DNS name and a TLS reverse proxy for the HTTP account API.
- A firewall that permits TCP 443 to the reverse proxy and UDP 9000 to this host.

## Start

From the repository root:

```sh
cp .env.example .env
# Replace the example value with: openssl rand -hex 32
docker compose up --build -d
docker compose logs -f nextcrime-server
```

The HTTP service listens on container port 8080 and the realtime UDP service on port 9000.
The compose file publishes both ports and stores the SQLite database in a named volume.
Keep `.env` private and never commit it.

## TLS and proxy

The built-in HTTP listener is plain HTTP. Put `/auth/register`, `/auth/login`, and
`/health` behind a TLS reverse proxy (for example Caddy or Nginx). Do not expose
TCP 8080 directly to the public internet. The proxy must overwrite, not append to,
`X-Forwarded-For` before enabling `NEXTCRIME_TRUST_PROXY=true`.

The UDP endpoint is not HTTP and must be forwarded directly as UDP 9000. Configure
the Unity multiplayer client with the public HTTPS base URL, UDP hostname, and port.
The client must never contain `NEXTCRIME_AUTH_SECRET`.

## Current protocol limits

The server currently authenticates accounts and replicates player position/facing.
It does not yet replicate vehicles, weapons, health, NPC state, mission state, inventory,
matchmaking, anti-cheat decisions, or durable player progression. SQLite is a single-node
development store. Back up the named volume before upgrades and do not treat this as
production-ready public matchmaking.
