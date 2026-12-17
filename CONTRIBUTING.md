# Contributing

1. Open an issue describing the problem or proposal before large changes.
2. Keep pull requests focused and include tests for behavior changes.
3. Run `cargo fmt --all -- --check`, `cargo clippy --workspace --all-targets -- -D warnings`, and `cargo test --workspace` for Rust changes.
4. Do not commit generated builds, secrets, signing keys, player data, or unlicensed assets.
5. Document protocol changes and compatibility implications.
6. Never trust client-supplied currency, inventory, rewards, positions, or moderation decisions.

Use descriptive commits and update the relevant docs when architecture or milestone status changes.