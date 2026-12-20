using System;
using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    public enum ThirdPersonSlideDiveBehavior : byte
    {
        Combined = 0,
        SlideOnly = 1,
        DiveOnly = 2,
    }

    public enum ThirdPersonAction : byte
    {
        None = 0,
        Slide = 1,
        Vault = 2,
        Mantle = 3,
        Grab = 4,
        Hang = 5,
        Climb = 6,
        DiveRollF = 7,
        DiveRollB = 8,
        DiveRollL = 9,
        DiveRollR = 10,
    }

    public enum ThirdPersonControlMode : byte
    {
        Local = 0,
        RemoteProxy = 1,
        ServerAuthoritative = 2,
    }

    [Flags]
    public enum ThirdPersonMotorFlags : uint
    {
        None = 0,
        Crouched = 1u << 0,
        Aiming = 1u << 1,
        Prone = 1u << 2,
        Diving = 1u << 3,
        DiveAirborne = 1u << 4,
        DiveLanded = 1u << 5,
        LowVault = 1u << 6,
        CrouchTransition = 1u << 7,
        SprintHeld = 1u << 8,
        IsSprinting = 1u << 9,
        IsTacticalSprinting = 1u << 10,
        IsTacStance = 1u << 11,
        OnSteepSlope = 1u << 12,
        CatchDuringJump = 1u << 13,
        SlideLaunched = 1u << 14,
        LoadoutSlide = 1u << 15,
        LastCrouch = 1u << 16,
        TurnedLow = 1u << 17,
        HeavyLanding = 1u << 18,
        IsGrounded = 1u << 19,
    }

    // Complete deterministic simulation state for client-side prediction,
    // server reconciliation, rollback replay, and remote snapshot interpolation.
    [Serializable]
    public struct ThirdPersonMotorState
    {
        public uint tick;
        public Vector3 position;
        public float yaw, pitch;
        public Vector3 horizontal;
        public float vertical, slipSpeed;
        public Vector3 recoveryVelocity;
        public float recoveryRemaining, recoveryDuration;
        public float slideEntrySpeed, slideCruise, slideFraming, sprintGrace, slideBuffer;
        public float sprintToFireRemaining, fireHoldTimer, fireBuffer;
        public float diveEntrySpeed, diveElapsed;
        public float tacticalCharge, elapsed, duration, crest, tapAge;
        public float takeoffY, edgeGrace, jumpBuffer, cooldown;
        public float proneTime, drawTime;
        public float airTime, landTime, landLength, stanceTime, turnTime, turnStart, turnDelta, gaitHold;
        public Vector3 travel, from, to, hangPoint, ledgeLip;
        public ThirdPersonAction action;
        public ThirdPersonMotorFlags flags;
        public sbyte shimmy;
        public sbyte mantleWeapon;
        public sbyte equippedSlot;
        public float capsuleHeight;
        public float movementSpeed;
    }

    [Serializable]
    public struct ThirdPersonCombatState
    {
        public int current;
        public int ammo0, ammo1, ammo2;
        public int reserve0, reserve1, reserve2;
        public uint raisedMask;
        public uint rngState;
        public int shots, burst;
        public float clock, next, finish, upperEnd, meleeEnd, contactAt, gestureUntil, fireUntil, lastShot;
        public float aimWeight, tacWeight, holdWeight, kick, sideKick;
        public bool stowed, drawPending;
    }

    [CreateAssetMenu(fileName = "MW3MovementProfile", menuName = "Zero_Point/Third Person Movement Profile")]
    public sealed class ThirdPersonMovementProfile : ScriptableObject
    {
        [Header("Simulation")]
        [Range(30, 120), Tooltip("Fixed simulation tick rate in Hz (64 or 120 recommended for multiplayer parity).")]
        public int tickRate = 64;
        public bool useFixedTick = true;

        [Header("MWIII Ruleset")]
        [Tooltip("MWIII (2023) is false: slide canceling does NOT refill tactical sprint.")]
        public bool refillTacticalOnSlideCancel = false;
        [Tooltip("Automatically enter tactical sprint when moving straight forward with charge available.")]
        public bool autoTacSprint = false;
        [Tooltip("Combined: C slides, Ctrl dives while sprinting. SlideOnly / DiveOnly lock both inputs.")]
        public ThirdPersonSlideDiveBehavior slideDiveBehavior = ThirdPersonSlideDiveBehavior.Combined;

        [Header("Locomotion & Hop")]
        [Min(0.1f)] public float walk = 2.25f;
        [Min(0.1f)] public float run = 5.5f;
        [Min(0.1f)] public float lowSpeed = 1.25f;
        [Min(0.1f)] public float proneSpeed = 0.65f;
        [Min(0.1f)] public float acceleration = 20f;
        [Range(0f, 1f)] public float airControl = 0.35f;
        [Min(0.1f)] public float tacticalSpeed = 7.1f;
        [Min(0.1f)] public float tacticalDuration = 3f;
        [Min(0.1f)] public float tacticalRecharge = 4f;
        [Min(0.05f)] public float tacDoubleTapWindow = 0.30f;
        [Min(0.1f), Tooltip("4.4 m/s at 17.15 m/s^2 gravity yields ~0.56 m apex.")]
        public float jumpSpeed = 4.4f;
        [Min(0.1f)] public float gravity = 17.15f;
        [Min(3f)] public float heavyLandingSpeed = 7f;

        [Header("Slide & Tactical Pads")]
        public bool tacticalPads = false;
        [Min(1f)] public float tacticalPadsDurationMultiplier = 1.25f;
        [Range(0f, 60f)] public float tacStanceCant = 32f;
        [Range(0.1f, 1f)] public float tacStanceSpreadFactor = 0.62f;
        [Min(0.5f)] public float slideCruiseSpeed = 4.35f;
        [Min(0.25f)] public float slideDuration = 1.15f;
        [Min(0.01f)] public float slideEntryTime = 0.45f;
        [Min(0.05f)] public float slideRecoveryTime = 0.6f;
        [Range(0f, 720f)] public float slideSteeringRate = 360f;
        [Min(0f)] public float slideToJumpBlend = 0.18f;
        [Min(0f)] public float jumpToSlideBlend = 0.14f;
        [Min(0f)] public float slideBufferTime = 0.12f;

        [Header("Dolphin Dive")]
        [Min(1f)] public float diveSpeedBoost = 1.08f;
        [Min(1f)] public float diveMinSpeed = 5.85f;
        [Min(0f)] public float diveJumpSpeed = 2.85f;
        [Min(0.3f)] public float diveDuration = 0.70f;
        [Min(1f)] public float diveFriction = 14f;

        public void ApplyTo(ThirdPersonMotor motor)
        {
            if (!motor) return;
            motor.tickRate = Mathf.Clamp(tickRate, 30, 120);
            motor.useFixedTick = useFixedTick;
            motor.refillTacticalOnSlideCancel = refillTacticalOnSlideCancel;
            motor.autoTacSprint = autoTacSprint;
            motor.slideDiveBehavior = slideDiveBehavior;
            motor.walk = walk;
            motor.run = run;
            motor.lowSpeed = lowSpeed;
            motor.proneSpeed = proneSpeed;
            motor.acceleration = acceleration;
            motor.airControl = airControl;
            motor.tacticalSpeed = tacticalSpeed;
            motor.tacticalDuration = tacticalDuration;
            motor.tacticalRecharge = tacticalRecharge;
            motor.tacDoubleTapWindow = tacDoubleTapWindow;
            motor.jumpSpeed = jumpSpeed;
            motor.gravity = gravity;
            motor.heavyLandingSpeed = heavyLandingSpeed;
            motor.slideToJumpBlend = slideToJumpBlend;
            motor.jumpToSlideBlend = jumpToSlideBlend;
            motor.slideBufferTime = slideBufferTime;
            motor.diveSpeedBoost = diveSpeedBoost;
            motor.diveMinSpeed = diveMinSpeed;
            motor.diveJumpSpeed = diveJumpSpeed;
            motor.diveDuration = diveDuration;
            motor.diveFriction = diveFriction;
            if (motor.slideSettings != null)
            {
                motor.slideSettings.tacticalPads = tacticalPads;
                motor.slideSettings.tacticalPadsDurationMultiplier = tacticalPadsDurationMultiplier;
                motor.slideSettings.tacStanceCant = tacStanceCant;
                motor.slideSettings.tacStanceSpreadFactor = tacStanceSpreadFactor;
                motor.slideSettings.cruiseSpeed = slideCruiseSpeed;
                motor.slideSettings.duration = slideDuration;
                motor.slideSettings.entryTime = slideEntryTime;
                motor.slideSettings.recoveryTime = slideRecoveryTime;
                motor.slideSettings.steeringRate = slideSteeringRate;
            }
        }
    }
}
