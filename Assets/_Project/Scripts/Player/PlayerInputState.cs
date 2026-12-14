using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Everything the movement simulation needs for one tick.
    /// Kept as a plain struct so it can later be sent over the network and replayed
    /// for client-side prediction without touching the movement code.
    /// </summary>
    public struct PlayerInputState
    {
        public Vector2 Move;        // x = strafe, y = forward, magnitude <= 1
        public float Yaw;           // degrees
        public float Pitch;         // degrees
        public bool AimHeld;
        public bool DodgePressed;
        public bool JumpHeld;
        public bool JumpPressed;    // pressed at least once since the previous tick
        public bool CrouchHeld;
        public bool CrouchPressed;  // pressed at least once since the previous tick (slide / slide cancel)
        public bool SprintHeld;
        public bool SprintPressed;  // pressed at least once since the previous tick (double-tap = tactical sprint)
    }
}
