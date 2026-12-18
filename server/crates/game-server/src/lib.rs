//! Server-authoritative movement simulation primitives.
//!
//! Network input is an untrusted request. The server owns position,
//! movement speed, and simulation time.

pub const SERVER_TICK_SECONDS: f32 = 1.0 / 20.0;
pub const PLAYER_MOVE_SPEED: f32 = 7.0;
pub const WORLD_COORDINATE_LIMIT: f32 = 1_000_000.0;

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Vec3 {
    pub x: f32,
    pub y: f32,
    pub z: f32,
}

impl Vec3 {
    pub const ZERO: Self = Self {
        x: 0.0,
        y: 0.0,
        z: 0.0,
    };

    fn is_finite(self) -> bool {
        self.x.is_finite() && self.y.is_finite() && self.z.is_finite()
    }

    fn magnitude_squared(self) -> f32 {
        self.x * self.x + self.y * self.y + self.z * self.z
    }

    fn normalized_or_zero(self) -> Self {
        let magnitude_squared = self.magnitude_squared();
        if magnitude_squared > 1.0 {
            let inverse_magnitude = magnitude_squared.sqrt().recip();
            Self {
                x: self.x * inverse_magnitude,
                y: self.y * inverse_magnitude,
                z: self.z * inverse_magnitude,
            }
        } else {
            self
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct InputCommand {
    /// Monotonically increasing per-player input sequence.
    pub sequence: u64,
    /// Desired movement direction, not a claimed position or velocity.
    pub movement: Vec3,
    /// Desired facing angle in degrees around the vertical axis.
    pub yaw: f32,
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct PlayerState {
    /// Position is authoritative and only changed by server simulation.
    pub position: Vec3,
    pub yaw: f32,
    pub last_processed_sequence: Option<u64>,
}

impl Default for PlayerState {
    fn default() -> Self {
        Self {
            position: Vec3::ZERO,
            yaw: 0.0,
            last_processed_sequence: None,
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum InputError {
    StaleSequence,
    NonFiniteMovement,
    NonFiniteRotation,
    WorldBoundaryExceeded,
}

impl PlayerState {
    /// Apply one input using the fixed server tick. Client-provided delta time
    /// is deliberately absent so clients cannot speed up their simulation.
    pub fn apply_input(&mut self, command: InputCommand) -> Result<(), InputError> {
        if self
            .last_processed_sequence
            .is_some_and(|last| command.sequence <= last)
        {
            return Err(InputError::StaleSequence);
        }
        if !command.movement.is_finite() {
            return Err(InputError::NonFiniteMovement);
        }
        if !command.yaw.is_finite() {
            return Err(InputError::NonFiniteRotation);
        }

        let direction = command.movement.normalized_or_zero();
        let distance = PLAYER_MOVE_SPEED * SERVER_TICK_SECONDS;
        let next_position = Vec3 {
            x: self.position.x + direction.x * distance,
            y: self.position.y + direction.y * distance,
            z: self.position.z + direction.z * distance,
        };

        if !next_position.is_finite()
            || next_position.x.abs() > WORLD_COORDINATE_LIMIT
            || next_position.y.abs() > WORLD_COORDINATE_LIMIT
            || next_position.z.abs() > WORLD_COORDINATE_LIMIT
        {
            return Err(InputError::WorldBoundaryExceeded);
        }

        self.position = next_position;
        self.yaw = command.yaw.rem_euclid(360.0);
        self.last_processed_sequence = Some(command.sequence);
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn command(sequence: u64, x: f32, y: f32, z: f32) -> InputCommand {
        InputCommand {
            sequence,
            movement: Vec3 { x, y, z },
            yaw: 0.0,
        }
    }

    #[test]
    fn server_moves_player_at_fixed_tick_speed() {
        let mut player = PlayerState::default();
        player.apply_input(command(1, 1.0, 0.0, 0.0)).unwrap();
        assert!((player.position.x - 0.35).abs() < 0.0001);
        assert_eq!(player.position.y, 0.0);
    }

    #[test]
    fn diagonal_input_is_normalized() {
        let mut player = PlayerState::default();
        player.apply_input(command(1, 1.0, 0.0, 1.0)).unwrap();
        let distance = player.position.magnitude_squared().sqrt();
        assert!((distance - 0.35).abs() < 0.0001);
    }

    #[test]
    fn zero_input_does_not_move_player() {
        let mut player = PlayerState::default();
        player.apply_input(command(1, 0.0, 0.0, 0.0)).unwrap();
        assert_eq!(player.position, Vec3::ZERO);
    }

    #[test]
    fn duplicate_or_old_sequences_are_rejected() {
        let mut player = PlayerState::default();
        player.apply_input(command(4, 1.0, 0.0, 0.0)).unwrap();
        assert_eq!(
            player.apply_input(command(4, 1.0, 0.0, 0.0)),
            Err(InputError::StaleSequence)
        );
        assert_eq!(
            player.apply_input(command(3, 1.0, 0.0, 0.0)),
            Err(InputError::StaleSequence)
        );
    }

    #[test]
    fn non_finite_input_is_rejected_without_mutation() {
        let mut player = PlayerState::default();
        assert_eq!(
            player.apply_input(command(1, f32::NAN, 0.0, 0.0)),
            Err(InputError::NonFiniteMovement)
        );
        assert_eq!(player.last_processed_sequence, None);
        assert_eq!(player.position, Vec3::ZERO);
    }

    #[test]
    fn infinite_input_is_rejected() {
        let mut player = PlayerState::default();
        assert_eq!(
            player.apply_input(command(1, f32::INFINITY, 0.0, 0.0)),
            Err(InputError::NonFiniteMovement)
        );
    }

    #[test]
    fn player_rotation_is_normalized_and_server_authoritative() {
        let mut player = PlayerState::default();
        let mut input = command(1, 0.0, 0.0, 0.0);
        input.yaw = 450.0;
        player.apply_input(input).unwrap();
        assert!((player.yaw - 90.0).abs() < 0.0001);
    }

    #[test]
    fn non_finite_rotation_is_rejected_without_mutation() {
        let mut player = PlayerState::default();
        let mut input = command(1, 1.0, 0.0, 0.0);
        input.yaw = f32::NAN;
        assert_eq!(
            player.apply_input(input),
            Err(InputError::NonFiniteRotation)
        );
        assert_eq!(player.last_processed_sequence, None);
        assert_eq!(player.position, Vec3::ZERO);
    }

    #[test]
    fn world_boundary_is_enforced() {
        let mut player = PlayerState {
            position: Vec3 {
                x: WORLD_COORDINATE_LIMIT,
                y: 0.0,
                z: 0.0,
            },
            yaw: 0.0,
            last_processed_sequence: None,
        };
        assert_eq!(
            player.apply_input(command(1, 1.0, 0.0, 0.0)),
            Err(InputError::WorldBoundaryExceeded)
        );
        assert_eq!(player.last_processed_sequence, None);
    }

    #[test]
    fn rejected_input_does_not_consume_sequence() {
        let mut player = PlayerState::default();
        assert_eq!(
            player.apply_input(command(10, f32::NAN, 0.0, 0.0)),
            Err(InputError::NonFiniteMovement)
        );
        player.apply_input(command(10, 1.0, 0.0, 0.0)).unwrap();
        assert_eq!(player.last_processed_sequence, Some(10));
    }
}
