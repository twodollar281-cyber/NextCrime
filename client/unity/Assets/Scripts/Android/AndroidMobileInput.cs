using UnityEngine;

namespace NextCrime
{
    /// <summary>Shared touch/gamepad input state for Android gameplay systems.</summary>
    public static class AndroidMobileInput
    {
        public static Vector2 Move { get; internal set; }
        public static Vector2 Look { get; internal set; }
        public static bool SprintHeld { get; internal set; }
        public static bool JumpPressed { get; internal set; }
        public static bool InteractPressed { get; internal set; }
        public static bool FireHeld { get; internal set; }
        public static bool AimHeld { get; internal set; }
        public static bool BrakeHeld { get; internal set; }
        public static bool HandbrakeHeld { get; internal set; }
        public static float Throttle { get; internal set; }
        public static float Steering { get; internal set; }
        public static bool ReloadPressed { get; internal set; }
        public static bool ChangeWeaponPressed { get; internal set; }
        public static bool PausePressed { get; internal set; }

        public static bool ConsumeJump()
        {
            bool value = JumpPressed; JumpPressed = false; return value;
        }
        public static bool ConsumeReload()
        {
            bool value=ReloadPressed;ReloadPressed=false;return value;
        }
        public static bool ConsumeWeaponChange()
        {
            bool value=ChangeWeaponPressed;ChangeWeaponPressed=false;return value;
        }
        public static bool ConsumeInteract()
        {
            bool value = InteractPressed; InteractPressed = false; return value;
        }
        public static void ConsumeFrameButtons()
        {
            JumpPressed = InteractPressed = ReloadPressed = ChangeWeaponPressed = PausePressed = false;
            Look = Vector2.zero;
        }
    }
}
