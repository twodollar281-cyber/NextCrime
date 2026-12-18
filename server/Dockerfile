FROM rust:1.100-bookworm AS builder
WORKDIR /workspace/server
COPY server/Cargo.toml ./Cargo.toml
COPY server/crates/game-server/Cargo.toml ./crates/game-server/Cargo.toml
COPY server/crates/game-server/src ./crates/game-server/src
RUN cargo build --release --manifest-path Cargo.toml -p nextcrime-server

FROM debian:bookworm-slim
RUN useradd --system --create-home --uid 10001 nextcrime \
    && mkdir -p /var/lib/nextcrime \
    && chown -R nextcrime:nextcrime /var/lib/nextcrime
COPY --from=builder /workspace/server/target/release/nextcrime-server /usr/local/bin/nextcrime-server
USER nextcrime
ENV NEXTCRIME_BIND=0.0.0.0:8080 \
    NEXTCRIME_UDP_BIND=0.0.0.0:9000 \
    NEXTCRIME_DB_PATH=/var/lib/nextcrime/nextcrime.sqlite3
EXPOSE 8080/tcp 9000/udp
VOLUME ["/var/lib/nextcrime"]
ENTRYPOINT ["/usr/local/bin/nextcrime-server"]
