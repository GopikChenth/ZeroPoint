using System;
using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// All movement tuning values in one place. Units are metres and seconds.
    /// The model is Quake/Source-style: ground friction + acceleration, air strafing with a
    /// low air speed cap (what makes bunny hopping and surfing possible).
    /// </summary>
    /// <summary>How the crouch button drives a slide. Meant to become a player option in the settings menu.</summary>
    public enum SlideInputMode
    {
        /// <summary>Hold crouch to keep sliding; let go to stand up.</summary>
        Hold,
        /// <summary>Tap crouch once; the slide runs on its own until it ends or is cancelled.</summary>
        Tap,
    }

    [Serializable]
    public class PlayerMovementSettings
    {
        // All fields are value types. Runtime changes (e.g. F1) stay per player.
        public PlayerMovementSettings Copy() => (PlayerMovementSettings)MemberwiseClone();

        public float DirectionMultiplier(Vector2 move)
        {
            if (move.sqrMagnitude < 1e-8f) return 1f;
            Vector2 dir = move.normalized;
            dir.x *= strafeMultiplier;
            if (dir.y < 0f) dir.y *= backwardMultiplier;
            return dir.magnitude;
        }

        [Header("Simulation")]
        [Tooltip("Movement ticks per second. Fixed so movement feels identical at any FPS (and is network-ready).")]
        public int tickRate = 64;

        [Header("Capsule")]
        public float radius = 0.35f;
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        public float standEyeHeight = 1.62f;
        public float crouchEyeHeight = 0.95f;
        [Tooltip("How fast the eye moves when crouching/standing on the ground (m/s).")]
        public float eyeHeightSpeed = 7f;
        public float stepOffset = 0.4f;
        [Range(0f, 89f)] public float slopeLimit = 46f;

        [Header("Ground")]
        public float walkSpeed = 5.0f;
        [Range(0f, 1f)] public float strafeMultiplier = 0.84f;
        [Range(0f, 1f)] public float backwardMultiplier = 0.72f;
        [Tooltip("Maximum grounded aim speed in m/s. Zero disables aim restrictions.")]
        [Min(0f)] public float aimSpeed = 2.9f;
        public float sprintSpeed = 7.5f;
        public float crouchSpeed = 2.6f;
        [Tooltip("Brake toward input directly and prevent ramp surfing.")]
        public bool directMovement;
        [Min(1f)] public float moveAcceleration = 60f;
        [Min(1f)] public float moveBraking = 160f;
        [Min(0f)] public float airSteering = 4f;
        [Tooltip("Source-style acceleration when direct movement is off.")]
        public float groundAccel = 10f;
        public float groundFriction = 6f;
        [Tooltip("Ground friction with movement input released. Does not affect slides or air movement.")]
        [Min(0f)] public float releaseFriction = 24f;
        [Tooltip("Below this speed friction acts as if you were moving at this speed, so you stop crisply.")]
        public float stopSpeed = 1.9f;
        [Tooltip("Downward speed used to keep you glued to slopes and stairs.")]
        public float groundStickSpeed = 5f;
        public float groundCheckDistance = 0.08f;

        [Header("Air")]
        public float gravity = 18f;
        public float jumpSpeed = 6.0f;
        [Tooltip("Air acceleration. 10-12 feels like CS, 100+ feels like a bhop server.")]
        public float airAccel = 12f;
        [Tooltip("Max speed you can add in your wish direction per tick in the air. Low cap = air strafing.")]
        public float airSpeedCap = 0.6f;
        public float maxFallSpeed = 50f;
        [Tooltip("Respawn automatically after falling this many metres below the spawn point (off the map). 0 = never.")]
        public float fallRespawnDepth = 50f;
        [Tooltip("Hard cap on horizontal speed. 0 = unlimited.")]
        public float maxHorizontalSpeed = 25f;

        [Header("Jump assists")]
        [Tooltip("Jump pressed this long before landing still counts (makes timed bhops forgiving).")]
        public float jumpBufferTime = 0.1f;
        [Tooltip("You can still jump this long after walking off a ledge.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Holding jump bhops automatically on landing.")]
        public bool autoBhop = false;

        [Header("Slide (crouch while sprinting)")]
        [Tooltip("Hold: slide while crouch is held, release to stand.\nTap: one press starts a slide that runs on its own.")]
        public SlideInputMode slideInputMode = SlideInputMode.Hold;
        public float slideMinStartSpeed = 5.0f;
        public float slideBoost = 2.5f;
        [Tooltip("The boost can't push you above this speed.")]
        public float slideBoostCap = 10f;
        public float slideFriction = 1.2f;
        [Tooltip("Extra acceleration down slopes while sliding.")]
        public float slideSlopeGravity = 15f;
        public float slideEndSpeed = 3f;
        public float slideCooldown = 0.6f;
        [Tooltip("A slide ends on its own after this long (you stay crouched if crouch is held). 0 = no limit.")]
        public float slideMaxDuration = 1.1f;

        [Header("Slide cancel (stand up mid-slide, keep momentum)")]
        [Tooltip("Pressing sprint mid-slide cancels it.")]
        public bool slideCancelWithSprint = true;
        [Tooltip("Pressing crouch again mid-slide cancels it (Tap mode only; in Hold mode crouch is already held).")]
        public bool slideCancelWithCrouch = true;
        [Tooltip("Hold mode: letting go of crouch counts as a slide cancel (refills tactical sprint, short cooldown) instead of a normal slide end.")]
        public bool slideReleaseCancels = false;
        [Tooltip("Minimum time before cancelling or ending a Hold slide by release.")]
        public float slideCancelMinTime = 0.1f;
        [Tooltip("Slide cooldown after a cancel (shorter than a full slide's cooldown).")]
        public float slideCancelCooldown = 0.2f;
        [Tooltip("Modern Warfare style: cancelling a slide refills tactical sprint.")]
        public bool slideCancelRefreshesTacticalSprint = true;

        [Header("Tactical sprint (double-tap sprint)")]
        public bool tacticalSprintEnabled = true;
        public float tacticalSprintSpeed = 9.5f;
        [Tooltip("How long a full tactical sprint lasts.")]
        public float tacticalSprintDuration = 3f;
        [Tooltip("Seconds to refill from empty.")]
        public float tacticalSprintRecharge = 4f;
        [Tooltip("Max time between the two sprint taps.")]
        public float doubleTapWindow = 0.3f;

        [Header("Mantle / vault (press jump at the obstacle)")]
        public bool traversalEnabled = true;
        [Tooltip("Assist: sprinting into a low wall vaults over it without pressing jump.")]
        public bool autoVaultWhenSprinting = false;
        [Tooltip("Assist: in the air, just holding jump grabs a ledge (CoD 'automatic mantle'). Off = press jump at the ledge.")]
        public bool grabLedgeWhileHoldingJump = false;
        [Tooltip("How far in front of the capsule ledges are detected.")]
        public float traversalReach = 0.6f;
        public float mantleMinHeight = 0.45f;
        [Tooltip("Highest ledge you can climb (measured from the feet).")]
        public float mantleMaxHeight = 2.1f;
        [Tooltip("Mantle time; scaled 0.75x for low ledges up to 1.25x for the highest.")]
        public float mantleDuration = 0.6f;
        [Tooltip("Obstacles up to this high and this deep are vaulted over instead of climbed onto.")]
        public float vaultMaxHeight = 1.2f;
        public float vaultMaxDepth = 1.0f;
        [Tooltip("How far above the obstacle the vault arc peaks.")]
        public float vaultClearance = 0.15f;
        [Tooltip("Speed through and out of a vault if you were moving slower.")]
        public float vaultMinSpeed = 4f;
        public float vaultMinDuration = 0.3f;
        public float vaultMaxDuration = 0.7f;

        [Header("Ledge hang (jump at a high ledge = hang, jump again = climb)")]
        public bool ledgeHangEnabled = true;
        [Tooltip("Ledges at least this high above the feet are hung from first; lower ones are climbed in one go. " +
                 "Set to mantleMinHeight to hang on every ledge.")]
        public float ledgeHangMinHeight = 1.6f;
        [Tooltip("Ledge height above the feet while hanging (1.5 m puts the eyes just over the edge).")]
        public float ledgeHangHeight = 1.5f;
        [Tooltip("Time to move into the hang.")]
        public float ledgeHangEnterTime = 0.2f;
        [Tooltip("Jump presses this soon after grabbing are ignored, so one press can't grab and climb.")]
        public float ledgeHangMinTime = 0.15f;
        [Tooltip("Time to climb up from a hang (pull up, knee onto the ledge, stand).")]
        public float ledgeClimbDuration = 0.9f;
        [Tooltip("Push away from the wall when letting go (crouch, or move away from the wall).")]
        public float ledgeDropPush = 1.5f;
        [Tooltip("No ledge grabs for this long after letting go.")]
        public float ledgeRegrabCooldown = 0.5f;
    }
}
