using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace ZeroPoint.ThirdPerson {
public struct ThirdPersonInput {
    public uint tick;
    public Vector2 move, look;
    public bool prone, inspect, melee, jump, crouch, sprint, dodge, slide, aim, swap, fire, pressed, reload, release, lockMouse;
    public int slot, cycle;
    public bool jog, gamepad, jumpHeld;
    // Combine an incoming frame input into a fixed-tick buffer so edge presses
    // are never dropped at high frame rates (e.g. 144/240 FPS over a 64 Hz tick).
    public void Accumulate(in ThirdPersonInput next) {
        move = next.move;
        look += next.look;
        prone |= next.prone;
        inspect |= next.inspect;
        melee |= next.melee;
        jump |= next.jump;
        jumpHeld = next.jumpHeld;
        crouch |= next.crouch;
        sprint = next.sprint;
        dodge |= next.dodge;
        slide |= next.slide;
        aim = next.aim;
        swap |= next.swap;
        fire = next.fire;
        pressed |= next.pressed;
        reload |= next.reload;
        release |= next.release;
        lockMouse |= next.lockMouse;
        jog = next.jog;
        gamepad = next.gamepad;
        if (next.slot >= 0) slot = next.slot;
        cycle += next.cycle;
    }
    public void ClearEdges() {
        look = Vector2.zero;
        prone = inspect = melee = jump = crouch = dodge = slide = swap = pressed = reload = release = lockMouse = false;
        slot = -1;
        cycle = 0;
    }
    public static ThirdPersonInput Read() {
        var v = new ThirdPersonInput { slot = -1 };
#if ENABLE_INPUT_SYSTEM
        var k=Keyboard.current; var m=Mouse.current;
        // ReadValue applies the Input System stick dead zone. Keep the
        // remaining magnitude so the player can creep or crawl slowly.
        var pad=Gamepad.current;
        var stick=pad!=null ? pad.leftStick.ReadValue() : Vector2.zero;
        float wheel=0;
        v.move=stick;
        if(k!=null){
        v.move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
        if(v.move==Vector2.zero)v.move=stick;
        v.prone=k.leftCtrlKey.wasPressedThisFrame || k.rightCtrlKey.wasPressedThisFrame || k.zKey.wasPressedThisFrame;
        v.inspect=k.iKey.wasPressedThisFrame;
        v.melee=k.fKey.wasPressedThisFrame;
        v.jump=k.spaceKey.wasPressedThisFrame; v.crouch=k.cKey.wasPressedThisFrame;
        v.jumpHeld=k.spaceKey.isPressed;
        v.sprint=k.leftShiftKey.isPressed; v.dodge=k.qKey.wasPressedThisFrame;
        v.jog=k.leftAltKey.isPressed;
        v.swap=k.vKey.wasPressedThisFrame;
        v.reload=k.rKey.wasPressedThisFrame; v.release=k.escapeKey.wasPressedThisFrame;
        bool unarmed=k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame || k.xKey.wasPressedThisFrame;
        v.slot=(k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame)?4:k.digit1Key.wasPressedThisFrame?0:k.digit2Key.wasPressedThisFrame?1:k.digit3Key.wasPressedThisFrame?2:unarmed?3:-1;
        }
        if(m!=null){
            v.look=m.delta.ReadValue()*.13f;
            v.aim=m.rightButton.isPressed; v.fire=m.leftButton.isPressed; v.pressed=m.leftButton.wasPressedThisFrame;
            v.lockMouse=v.pressed;
            wheel=m.scroll.ReadValue().y;
        }
        if(pad!=null){
            var look=pad.rightStick.ReadValue();
            v.gamepad=stick!=Vector2.zero || look!=Vector2.zero ||
                pad.buttonNorth.isPressed || pad.buttonSouth.isPressed || pad.buttonEast.isPressed ||
                pad.buttonWest.isPressed || pad.dpad.ReadValue()!=Vector2.zero || pad.leftTrigger.isPressed ||
                pad.rightTrigger.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
                pad.leftStickButton.isPressed || pad.rightStickButton.isPressed || pad.startButton.isPressed ||
                pad.selectButton.isPressed;
            v.look+=look*Mathf.Lerp(65,185,look.sqrMagnitude)*(pad.leftTrigger.isPressed?.62f:1)*Time.unscaledDeltaTime;
            v.jog|=stick!=Vector2.zero && v.move==stick;
            v.sprint|=pad.leftStickButton.isPressed;
            v.jump|=pad.buttonSouth.wasPressedThisFrame;
            v.jumpHeld|=pad.buttonSouth.isPressed;
            v.crouch|=pad.buttonEast.wasPressedThisFrame;
            v.prone|=pad.dpad.down.wasPressedThisFrame;
            v.aim|=pad.leftTrigger.isPressed;
            v.fire|=pad.rightTrigger.isPressed;
            v.pressed|=pad.rightTrigger.wasPressedThisFrame;
            v.reload|=pad.buttonWest.wasPressedThisFrame;
            v.melee|=pad.rightStickButton.wasPressedThisFrame;
            v.swap|=pad.leftShoulder.wasPressedThisFrame;
            v.dodge|=pad.rightShoulder.wasPressedThisFrame;
            v.inspect|=pad.dpad.up.wasPressedThisFrame;
            if(pad.dpad.left.wasPressedThisFrame)v.slot=3;
            if(pad.buttonNorth.wasPressedThisFrame)wheel=-1;
            if(pad.dpad.right.wasPressedThisFrame)wheel=1;
            v.release|=pad.selectButton.wasPressedThisFrame;
            v.lockMouse|=pad.startButton.wasPressedThisFrame;
        }
#else
        v.move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        v.look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2;
        v.prone=Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl) || Input.GetKeyDown(KeyCode.Z);
        v.inspect=Input.GetKeyDown(KeyCode.I);
        v.melee=Input.GetKeyDown(KeyCode.F);
        v.jump=Input.GetKeyDown(KeyCode.Space); v.crouch=Input.GetKeyDown(KeyCode.C);
        v.jumpHeld=Input.GetKey(KeyCode.Space);
        v.sprint=Input.GetKey(KeyCode.LeftShift); v.dodge=Input.GetKeyDown(KeyCode.Q);
        v.jog=Input.GetKey(KeyCode.LeftAlt);
        v.swap=Input.GetKeyDown(KeyCode.V);
        v.aim=Input.GetMouseButton(1);v.fire=Input.GetMouseButton(0);v.pressed=Input.GetMouseButtonDown(0);
        v.reload=Input.GetKeyDown(KeyCode.R);v.release=Input.GetKeyDown(KeyCode.Escape);v.lockMouse=v.pressed;
        float wheel=Input.mouseScrollDelta.y;
        bool unarmed=Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4) || Input.GetKeyDown(KeyCode.X);
        v.slot=(Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5))?4:Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:Input.GetKeyDown(KeyCode.Alpha3)?2:unarmed?3:-1;
#endif
        v.cycle=wheel<0 ? 1 : wheel>0 ? -1 : 0;
        v.move=Vector2.ClampMagnitude(v.move,1);
        return v;
    }
}
[System.Serializable]
public class ThirdPersonSlideSettings {
    [Tooltip("Use the equipped weapon's slide animation instead of the shared running slide.")]
    public bool useLoadoutSlide;
    [Min(.5f), Tooltip("Travel speed in metres per second after easing out of the sprint.")]
    public float cruiseSpeed=4.35f;
    [Min(.25f), Tooltip("Seconds per full slide. Increase this for more distance.")]
    public float duration=1.15f;
    [Min(.01f), Tooltip("Seconds to blend incoming momentum into the slide.")]
    public float entryTime=.45f;
    [Min(.05f), Tooltip("Seconds to return to the requested movement speed. Longer is gentler.")]
    public float recoveryTime=.6f;
    [Range(0,720), Tooltip("Maximum heading change in degrees per second during a slide. Zero locks the starting direction.")]
    public float steeringRate=360f;
    [Header("MWIII Slide Combat")]
    [Tooltip("Tactical Pads: allow full ADS while sliding and extend slide distance.")]
    public bool tacticalPads;
    [Min(1f), Tooltip("Slide duration multiplier when Tactical Pads is enabled.")]
    public float tacticalPadsDurationMultiplier=1.25f;
    [Range(0,60), Tooltip("Inward weapon cant (degrees) during mid-slide Tac-Stance.")]
    public float tacStanceCant=32f;
    [Range(.1f,1f), Tooltip("Spread multiplier relative to hipfire during mid-slide Tac-Stance.")]
    public float tacStanceSpreadFactor=.62f;
}

[System.Serializable]
public class ThirdPersonCameraSettings {
    public bool leftShoulder;
    [Range(.1f,3)] public float sensitivity=1;
    [Range(0,1), Tooltip("Fraction of weapon recoil applied to the view. Zero keeps the camera steady.")]
    public float cameraRecoil=.20f;
    [Range(1,2)] public float height=1.54f;
    [Range(.5f,4)] public float distance=1.60f, sprintDistance=1.78f, aimDistance=1.22f;
    [Range(0,1)] public float shoulder=.49f, aimShoulder=.49f;
    [Range(30,100)] public float hipFov=58, sprintFov=62, aimFov=50;
    [Range(0,.65f)] public float slideDrop=.40f;
}

[RequireComponent(typeof(CharacterController))]
public sealed partial class ThirdPersonMotor:MonoBehaviour {
    public Camera view;
    public Animator body;
    public ThirdPersonCombat combat;
    public LayerMask environment=Physics.DefaultRaycastLayers;
    [Header("Profile & Networking")]
    public ThirdPersonMovementProfile movementProfile;
    public ThirdPersonControlMode controlMode = ThirdPersonControlMode.Local;
    [Range(30,120)] public int tickRate=64;
    public bool useFixedTick=true;
    [Header("MWIII Ruleset")]
    [Tooltip("MWIII (2023) is false: slide canceling does NOT refill tactical sprint.")]
    public bool refillTacticalOnSlideCancel=false;
    [Tooltip("Automatically enter tactical sprint when moving straight forward with charge.")]
    public bool autoTacSprint=false;
    public ThirdPersonSlideDiveBehavior slideDiveBehavior=ThirdPersonSlideDiveBehavior.Combined;
    public float walk=2.25f, run=5.5f, lowSpeed=1.25f, proneSpeed=.65f, acceleration=20, tacticalSpeed=7.1f, jumpSpeed=4.4f, gravity=17.15f;
    public float tacticalDuration=3f, tacticalRecharge=4f, tacDoubleTapWindow=.30f;
    [Header("Slide / Jump Blend")]
    [Min(0)] public float slideToJumpBlend=.18f;
    [Min(0)] public float jumpToSlideBlend=.14f;
    [Min(0)] public float slideBufferTime=.12f;
    [Header("Dolphin Dive")]
    [Min(1f)] public float diveSpeedBoost=1.08f;
    [Min(1f)] public float diveMinSpeed=5.85f;
    [Min(0f)] public float diveJumpSpeed=2.85f;
    [Min(.3f)] public float diveDuration=.70f;
    [Min(1f)] public float diveFriction=14f;
    public ThirdPersonSlideSettings slideSettings = new ThirdPersonSlideSettings();
    Vector3 recoveryVelocity;
    float slideEntrySpeed, sprintGrace, slideBuffer;
    float sprintToFireRemaining, fireHoldTimer, fireBuffer;
    float diveEntrySpeed, diveElapsed;
    bool loadoutSlide, slideLaunched, diveAirborne, diveLanded;
    public bool IsSliding => Sliding;
    FirstPersonPresentation firstPerson;
    public bool IsFirstPerson => firstPerson != null && firstPerson.Active;
    public bool SetFirstPerson(bool enabled){
        if(enabled && (controlMode!=ThirdPersonControlMode.Local || !view || !body || !combat))return false;
        if(enabled && firstPerson==null){
            var rig=view.GetComponentInChildren<ZeroPoint.Player.FirstPersonArms>(true);
            if(!rig || !rig.viewCamera || rig.viewCamera==view)return false;
            firstPerson=new FirstPersonPresentation(this,rig);
        }
        firstPerson?.SetActive(enabled);
        return IsFirstPerson==enabled;
    }
    public bool IsTacStance { get; private set; }
    public bool IsAiming => aiming;
    public bool CanFireWeapon => sprintToFireRemaining<=0f;
    public float SprintToFireRemaining => sprintToFireRemaining;
    public bool IsDiving => diving;
    public bool IsDiveAirborne => diveAirborne;
    public float HangDrawTime => drawTime;
    public uint SimTick { get; private set; }
    public uint playerId;
    public bool suppressEffects;
    public float remoteInterpolationDelayTicks = 2f;
    public event System.Action<ThirdPersonAction, ThirdPersonAction> OnActionChanged;
    public ThirdPersonAction ActionId => ParseAction(moveSpecial);
    float tickAccumulator, pendingCombatDt, remoteRenderTick;
    Vector3 previousTickPosition, renderOffset;
    bool havePreviousTick, releasedCursor, discardMouseDelta;
    float cameraGround, cameraGroundVelocity;
    bool trackingGround;
    ThirdPersonInput pendingInput = new ThirdPersonInput { slot = -1 };
    bool hasPendingInput, hasInjectedInput;
    ThirdPersonInput injectedInput = new ThirdPersonInput { slot = -1 };
    readonly ThirdPersonRemoteBuffer remoteBuffer = new ThirdPersonRemoteBuffer(16);
    bool hasRemoteTarget;
    public ThirdPersonRemoteBuffer RemoteBuffer => remoteBuffer;
    void SyncCombatRole() {
        if (!combat) return;
        combat.isLocalPlayer = controlMode == ThirdPersonControlMode.Local;
        combat.authoritativeDamage = controlMode != ThirdPersonControlMode.RemoteProxy;
        combat.ownerId = playerId;
        combat.ownerRoot = transform;
        combat.suppressEffects = suppressEffects;
    }
    public void ReplayStep(in ThirdPersonInput value, float dt) {
        bool prev = suppressEffects;
        suppressEffects = true;
        bool prevCombat = combat && combat.suppressEffects;
        if (combat) combat.suppressEffects = true;
        try {
            Step(value, dt);
            if (combat && view) {
                float combatDt = pendingCombatDt;
                pendingCombatDt = 0f;
                var tickInput = value;
                tickInput.tick = SimTick;
                var flatLook = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
                bool facingLedge = flatLook.sqrMagnitude < .001f || Vector3.Dot(flatLook.normalized, travel) > .10f;
                bool ready = drawTime >= .24f && facingLedge;
                bool allowed = ready || Sliding || (!InAction && proneTime <= 0 && !IsTacticalSprinting);
                bool canFire = sprintToFireRemaining <= 0f && !IsTacticalSprinting;
                if (fireBuffer > 0 && canFire && allowed) { tickInput.pressed = true; tickInput.fire = true; }
                combat.Tick(tickInput, view, allowed, aiming, prone, crouched, drawTime > 0,
                    movementSpeed, canFire, IsTacStance, slideSettings.tacStanceCant,
                    slideSettings.tacStanceSpreadFactor, combatDt);
                if (fireBuffer > 0 && canFire && allowed) fireBuffer = 0;
            } else {
                pendingCombatDt = 0f;
            }
        } finally {
            suppressEffects = prev;
            if (combat) combat.suppressEffects = prevCombat;
        }
    }
    public void SubmitInput(in ThirdPersonInput value) {
        if (!hasInjectedInput) { injectedInput = value; hasInjectedInput = true; }
        else injectedInput.Accumulate(value);
    }
    static ThirdPersonAction ParseAction(string name) => name switch {
        "RunningSlide4UE5" => ThirdPersonAction.Slide,
        "Vault" => ThirdPersonAction.Vault,
        "Mantle" => ThirdPersonAction.Mantle,
        "Grab" => ThirdPersonAction.Grab,
        "Hang" => ThirdPersonAction.Hang,
        "Climb" => ThirdPersonAction.Climb,
        "DiveRoll_F" => ThirdPersonAction.DiveRollF,
        "DiveRoll_B" => ThirdPersonAction.DiveRollB,
        "DiveRoll_L" => ThirdPersonAction.DiveRollL,
        "DiveRoll_R" => ThirdPersonAction.DiveRollR,
        _ => ThirdPersonAction.None,
    };
    static string ActionName(ThirdPersonAction action) => action switch {
        ThirdPersonAction.Slide => "RunningSlide4UE5",
        ThirdPersonAction.Vault => "Vault",
        ThirdPersonAction.Mantle => "Mantle",
        ThirdPersonAction.Grab => "Grab",
        ThirdPersonAction.Hang => "Hang",
        ThirdPersonAction.Climb => "Climb",
        ThirdPersonAction.DiveRollF => "DiveRoll_F",
        ThirdPersonAction.DiveRollB => "DiveRoll_B",
        ThirdPersonAction.DiveRollL => "DiveRoll_L",
        ThirdPersonAction.DiveRollR => "DiveRoll_R",
        _ => "",
    };
    public ThirdPersonMotorState CaptureState() {
        var flags = ThirdPersonMotorFlags.None;
        if (crouched) flags |= ThirdPersonMotorFlags.Crouched;
        if (aiming) flags |= ThirdPersonMotorFlags.Aiming;
        if (prone) flags |= ThirdPersonMotorFlags.Prone;
        if (diving) flags |= ThirdPersonMotorFlags.Diving;
        if (diveAirborne) flags |= ThirdPersonMotorFlags.DiveAirborne;
        if (diveLanded) flags |= ThirdPersonMotorFlags.DiveLanded;
        if (lowVault) flags |= ThirdPersonMotorFlags.LowVault;
        if (crouchTransition) flags |= ThirdPersonMotorFlags.CrouchTransition;
        if (sprintHeld) flags |= ThirdPersonMotorFlags.SprintHeld;
        if (IsSprinting) flags |= ThirdPersonMotorFlags.IsSprinting;
        if (IsTacticalSprinting) flags |= ThirdPersonMotorFlags.IsTacticalSprinting;
        if (IsTacStance) flags |= ThirdPersonMotorFlags.IsTacStance;
        if (OnSteepSlope) flags |= ThirdPersonMotorFlags.OnSteepSlope;
        if (catchDuringJump) flags |= ThirdPersonMotorFlags.CatchDuringJump;
        if (slideLaunched) flags |= ThirdPersonMotorFlags.SlideLaunched;
        if (loadoutSlide) flags |= ThirdPersonMotorFlags.LoadoutSlide;
        if (lastCrouch) flags |= ThirdPersonMotorFlags.LastCrouch;
        if (turnedLow) flags |= ThirdPersonMotorFlags.TurnedLow;
        if (LastLanding == "Heavy") flags |= ThirdPersonMotorFlags.HeavyLanding;
        if (cc && cc.isGrounded) flags |= ThirdPersonMotorFlags.IsGrounded;
        return new ThirdPersonMotorState {
            tick = SimTick, position = transform.position, yaw = yaw, pitch = pitch,
            horizontal = horizontal, vertical = vertical, slipSpeed = slipSpeed,
            recoveryVelocity = recoveryVelocity, recoveryRemaining = recoveryRemaining, recoveryDuration = recoveryDuration,
            slideEntrySpeed = slideEntrySpeed, slideCruise = slideCruise, slideFraming = slideFraming,
            sprintGrace = sprintGrace, slideBuffer = slideBuffer,
            sprintToFireRemaining = sprintToFireRemaining, fireHoldTimer = fireHoldTimer, fireBuffer = fireBuffer,
            diveEntrySpeed = diveEntrySpeed, diveElapsed = diveElapsed,
            tacticalCharge = TacticalCharge, elapsed = elapsed, duration = duration, crest = crest, tapAge = tapAge,
            takeoffY = takeoffY, edgeGrace = edgeGrace, jumpBuffer = jumpBuffer, cooldown = cooldown,
            proneTime = proneTime, drawTime = drawTime,
            airTime = airTime, landTime = landTime, landLength = landLength, stanceTime = stanceTime,
            turnTime = turnTime, turnStart = turnStart, turnDelta = turnDelta, gaitHold = gaitHold,
            travel = travel, from = from, to = to, hangPoint = hangPoint, ledgeLip = ledgeLip,
            action = ActionId, flags = flags, shimmy = (sbyte)shimmy, mantleWeapon = (sbyte)mantleWeapon,
            equippedSlot = (sbyte)(combat ? combat.current : -1),
            capsuleHeight = cc ? cc.height : 1.82f, movementSpeed = movementSpeed,
        };
    }
    public void RestoreState(in ThirdPersonMotorState s) {
        if (!cc) cc = GetComponent<CharacterController>();
        bool wasEnabled = cc && cc.enabled;
        if (cc) cc.enabled = false;
        transform.SetPositionAndRotation(s.position, Quaternion.Euler(0, s.yaw, 0));
        if (cc) {
            cc.height = s.capsuleHeight > 0 ? s.capsuleHeight : 1.82f;
            cc.center = Vector3.up * (cc.height * .5f);
            bool primeGround = wasEnabled && (s.flags & ThirdPersonMotorFlags.IsGrounded) != 0 && s.vertical <= 0;
            float settle = primeGround ? Mathf.Max(.002f, cc.minMoveDistance * 2f) : 0f;
            if (primeGround) transform.position = s.position + Vector3.up * settle;
            Physics.SyncTransforms();
            cc.enabled = wasEnabled;
            // Re-enabling a CharacterController clears isGrounded until Move runs.
            // Prime contact when restoring a grounded snapshot so the next tick
            // matches the original run (zero reconciliation drift).
            if (primeGround) cc.Move(Vector3.down * (settle + .002f));
        }
        SimTick = s.tick; yaw = s.yaw; pitch = s.pitch;
        horizontal = s.horizontal; vertical = s.vertical; slipSpeed = s.slipSpeed;
        recoveryVelocity = s.recoveryVelocity; recoveryRemaining = s.recoveryRemaining; recoveryDuration = s.recoveryDuration;
        slideEntrySpeed = s.slideEntrySpeed; slideCruise = s.slideCruise; slideFraming = s.slideFraming;
        sprintGrace = s.sprintGrace; slideBuffer = s.slideBuffer;
        sprintToFireRemaining = s.sprintToFireRemaining; fireHoldTimer = s.fireHoldTimer; fireBuffer = s.fireBuffer;
        diveEntrySpeed = s.diveEntrySpeed; diveElapsed = s.diveElapsed;
        TacticalCharge = s.tacticalCharge; elapsed = s.elapsed; duration = s.duration; crest = s.crest; tapAge = s.tapAge;
        takeoffY = s.takeoffY; edgeGrace = s.edgeGrace; jumpBuffer = s.jumpBuffer; cooldown = s.cooldown;
        proneTime = s.proneTime; drawTime = s.drawTime;
        airTime = s.airTime; landTime = s.landTime; landLength = s.landLength; stanceTime = s.stanceTime;
        turnTime = s.turnTime; turnStart = s.turnStart; turnDelta = s.turnDelta; gaitHold = s.gaitHold;
        travel = s.travel; from = s.from; to = s.to; hangPoint = s.hangPoint; ledgeLip = s.ledgeLip;
        moveSpecial = ActionName(s.action);
        var f = s.flags;
        crouched = (f & ThirdPersonMotorFlags.Crouched) != 0;
        aiming = (f & ThirdPersonMotorFlags.Aiming) != 0;
        prone = (f & ThirdPersonMotorFlags.Prone) != 0;
        diving = (f & ThirdPersonMotorFlags.Diving) != 0;
        diveAirborne = (f & ThirdPersonMotorFlags.DiveAirborne) != 0;
        diveLanded = (f & ThirdPersonMotorFlags.DiveLanded) != 0;
        lowVault = (f & ThirdPersonMotorFlags.LowVault) != 0;
        crouchTransition = (f & ThirdPersonMotorFlags.CrouchTransition) != 0;
        sprintHeld = (f & ThirdPersonMotorFlags.SprintHeld) != 0;
        IsSprinting = (f & ThirdPersonMotorFlags.IsSprinting) != 0;
        IsTacticalSprinting = (f & ThirdPersonMotorFlags.IsTacticalSprinting) != 0;
        IsTacStance = (f & ThirdPersonMotorFlags.IsTacStance) != 0;
        OnSteepSlope = (f & ThirdPersonMotorFlags.OnSteepSlope) != 0;
        catchDuringJump = (f & ThirdPersonMotorFlags.CatchDuringJump) != 0;
        slideLaunched = (f & ThirdPersonMotorFlags.SlideLaunched) != 0;
        loadoutSlide = (f & ThirdPersonMotorFlags.LoadoutSlide) != 0;
        lastCrouch = (f & ThirdPersonMotorFlags.LastCrouch) != 0;
        turnedLow = (f & ThirdPersonMotorFlags.TurnedLow) != 0;
        LastLanding = (f & ThirdPersonMotorFlags.HeavyLanding) != 0 ? "Heavy" : "Soft";
        shimmy = s.shimmy;
        mantleWeapon = s.mantleWeapon;
        movementSpeed = s.movementSpeed;
        pendingCombatDt = 0;
        ResetFrameInput();
        support = null;
        if (combat && s.equippedSlot >= 0 && combat.current != s.equippedSlot) combat.Equip(s.equippedSlot);
    }
    public void ApplyRemoteState(in ThirdPersonMotorState state) {
        remoteBuffer.Push(in state);
        if (!hasRemoteTarget || Mathf.Abs(remoteRenderTick - state.tick) > 12f)
            remoteRenderTick = Mathf.Max(0f, state.tick - remoteInterpolationDelayTicks);
        hasRemoteTarget = true;
    }
    float recoveryRemaining, recoveryDuration;
    float slideCruise, slideFraming, cameraHeightVelocity;
    bool Sliding => moveSpecial=="RunningSlide4UE5";
    ThirdPersonStrideTurn strideTurn;
    Vector2 strideAxis;
    float gaitHold;
    float movementSpeed;

    void OnEnable(){
        var reader=GetComponent<ZeroPoint.Player.PlayerInputReader>();
        if(reader){
            slideSettings=reader.tpsSlide;
            cameraSettings=reader.tpsCamera;
        }
        if(movementProfile) movementProfile.ApplyTo(this);
        SyncCombatRole();
    }
    public bool OnSteepSlope { get; private set; }
    float slipSpeed;
    [Range(0,1)] public float airControl=.35f;
    public float TacticalCharge {get;private set;} = 1;
    public bool IsTacticalSprinting {get;private set;}
    public bool Traversing => moveSpecial=="Vault" || moveSpecial=="Mantle" || moveSpecial=="Grab" || moveSpecial=="Hang" || moveSpecial=="Climb";
    public bool CanPlantFeet => !LowPose && cc && cc.isGrounded && !OnSteepSlope && !InAction && vertical<=0;
    internal float MovementSpeed => movementSpeed;
    internal bool SettledFeet => !wasGait && !Turning && Footwork==null && stanceTime<=0 &&
        landTime<=0 && movementSpeed<.12f;
    float elapsed,duration,crest,tapAge=1;
    bool sprintHeld,wasGait;
    Vector3 hangPoint, ledgeLip;
    Collider ledge;
    bool catchDuringJump;
    float takeoffY, edgeGrace, jumpBuffer;

    void Jump(){
        jumpBuffer=edgeGrace=slideBuffer=0;
        slideLaunched=false;
        vertical=jumpSpeed;
        takeoffY=transform.position.y;
        catchDuringJump=true;
    }
    public ThirdPersonCameraSettings cameraSettings=new ThirdPersonCameraSettings();
    float aimBlend, sprintBlend, shoulderBlend=1, cameraReach=1;
    public bool IsSprinting { get; private set; }
    public bool captureCursor=true;
    CharacterController cc;
    float yaw,pitch=6,vertical,cooldown,side=1,camHeight=1.55f;
    bool crouched,aiming,prone,diving,lowVault;
    float proneTime;
    bool crouchTransition;
    const float ShimmySpeed=.65f;
    int shimmy;
    public bool IsProne => prone;
    bool LowPose => prone || proneTime>0;
    Vector3 horizontal,travel,from,to;
    string moveSpecial="",playing="";
    ThirdPersonInput input;
    public string CurrentMotion => playing;
    public bool InAction => moveSpecial != "";
    void Start(){
        cc=GetComponent<CharacterController>(); yaw=transform.eulerAngles.y;
        bool local=controlMode==ThirdPersonControlMode.Local;
        SyncCombatRole();
        if(local && captureCursor) Capture(true);
        if(body)body.applyRootMotion=false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(local) InitTuning();
#endif
    }
    void Capture(bool on){
        if(controlMode!=ThirdPersonControlMode.Local)return;
        Cursor.lockState=on?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!on;
        discardMouseDelta=on;
        ResetFrameInput();
    }
    void ResetFrameInput(){
        hasPendingInput=havePreviousTick=trackingGround=false;
        tickAccumulator=0;
        pendingInput=input=new ThirdPersonInput{slot=-1};
        renderOffset=Vector3.zero;
        if(strideTurn)strideTurn.renderOffset=Vector3.zero;
    }
    void OnApplicationFocus(bool focused){
        if(controlMode!=ThirdPersonControlMode.Local || !captureCursor)return;
        ResetFrameInput();
        fireBuffer=jumpBuffer=slideBuffer=0;
        discardMouseDelta=true;
    }
    void OnDisable(){
        SetFirstPerson(false);
        support=null;
        ResetFrameInput();
        RestoreMantleWeapon();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(tuningOpen)SetTuning(false);
#endif
        if(controlMode==ThirdPersonControlMode.Local && captureCursor)Capture(false);
    }
    Transform support;
    Vector3 supportLocal, supportWorld;
    Quaternion supportRotation;

    void TrackSupport(){
        support=null;
        if(Traversing){
            if(!ledge || ledge.gameObject.isStatic)return;
            support=ledge.transform;
        } else {
            if(!cc.isGrounded || OnSteepSlope || vertical>0)return;
            if(!Physics.SphereCast(transform.position+Vector3.up*(cc.radius+.12f),cc.radius*.82f,
                Vector3.down,out var hit,.36f,environment,QueryTriggerInteraction.Ignore) || hit.normal.y<.7f)return;
            if(hit.transform==transform || hit.transform.IsChildOf(transform) || hit.collider.gameObject.isStatic)return;
            support=hit.collider.transform;
        }
        supportWorld=transform.position;
        supportLocal=support.InverseTransformPoint(supportWorld);
        supportRotation=support.rotation;
    }

    void RideSupport(){
        if(!support || (!Traversing && !cc.isGrounded) || (transform.position-supportWorld).sqrMagnitude>.001f)return;
        Vector3 point=support.TransformPoint(supportLocal);
        Quaternion delta=support.rotation*Quaternion.Inverse(supportRotation);
        float angle=Vector3.SignedAngle(Vector3.forward,Vector3.ProjectOnPlane(delta*Vector3.forward,Vector3.up),Vector3.up);
        var spin=Quaternion.AngleAxis(angle,Vector3.up);
        yaw+=angle;
        turnStart+=angle;
        transform.rotation=spin*transform.rotation;
        horizontal=spin*horizontal;
        travel=spin*travel;
        if(Traversing){
            from=point+spin*(from-supportWorld);
            to=point+spin*(to-supportWorld);
            ledgeLip=point+spin*(ledgeLip-supportWorld);
            hangPoint=point+spin*(hangPoint-supportWorld);
            crest=ledgeLip.y+.06f;
        }
        var carry=point-supportWorld;
        if(carry.sqrMagnitude>1e-10f){
            cc.Move(carry);
            if(!Traversing)cc.Move(Vector3.down*.025f);
        }
    }

    void Update(){
        if(controlMode==ThirdPersonControlMode.RemoteProxy){
            if(hasRemoteTarget){
                float dt=Mathf.Max(1e-4f,Time.deltaTime);
                float rate=Mathf.Clamp(tickRate,30,120);
                float targetTick=Mathf.Max(0f,remoteBuffer.LatestTick-remoteInterpolationDelayTicks);
                remoteRenderTick+=dt*rate;
                if(Mathf.Abs(remoteRenderTick-targetTick)>6f) remoteRenderTick=targetTick;
                else remoteRenderTick=Mathf.Lerp(remoteRenderTick,targetTick,1f-Mathf.Exp(-6f*dt));
                if(remoteBuffer.Sample(remoteRenderTick,out var s)){
                    var velocity=(s.position-transform.position)/dt;
                    var local=Quaternion.Inverse(Quaternion.Euler(0,s.yaw,0))*velocity;
                    transform.SetPositionAndRotation(s.position,Quaternion.Euler(0,s.yaw,0));
                    yaw=s.yaw; pitch=s.pitch;
                    horizontal=s.horizontal; vertical=s.vertical;
                    moveSpecial=ActionName(s.action);
                    elapsed=s.elapsed; duration=s.duration;
                    ledgeLip=s.ledgeLip; travel=s.travel; from=s.from; to=s.to;
                    var f=s.flags;
                    lowVault=(f&ThirdPersonMotorFlags.LowVault)!=0;
                    crouched=(f&ThirdPersonMotorFlags.Crouched)!=0;
                    aiming=(f&ThirdPersonMotorFlags.Aiming)!=0;
                    prone=(f&ThirdPersonMotorFlags.Prone)!=0;
                    diving=(f&ThirdPersonMotorFlags.Diving)!=0;
                    IsSprinting=(f&ThirdPersonMotorFlags.IsSprinting)!=0;
                    IsTacticalSprinting=(f&ThirdPersonMotorFlags.IsTacticalSprinting)!=0;
                    IsTacStance=(f&ThirdPersonMotorFlags.IsTacStance)!=0;
                    OnSteepSlope=(f&ThirdPersonMotorFlags.OnSteepSlope)!=0;
                    LastLanding=(f&ThirdPersonMotorFlags.HeavyLanding)!=0?"Heavy":"Soft";
                    shimmy=s.shimmy;
                    proneTime=s.proneTime;
                    drawTime=s.drawTime;
                    movementSpeed=s.movementSpeed;
                    if(combat && s.equippedSlot>=0 && combat.current!=s.equippedSlot)
                        combat.Equip(s.equippedSlot);
                    Animate(new Vector2(local.x,local.z),dt);
                }
            }
            return;
        }
        ThirdPersonInput frameInput;
        if(controlMode==ThirdPersonControlMode.ServerAuthoritative){
            frameInput=hasInjectedInput ? injectedInput : new ThirdPersonInput{slot=-1};
            hasInjectedInput=false;
        } else {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(TuningInput()){
                discardMouseDelta=true;
                frameInput=new ThirdPersonInput{slot=-1};
            } else {
#endif
                frameInput=ThirdPersonInput.Read();
#if ENABLE_INPUT_SYSTEM
                bool toggleView=Keyboard.current!=null && Keyboard.current.f3Key.wasPressedThisFrame;
#else
                bool toggleView=Input.GetKeyDown(KeyCode.F3);
#endif
                if(toggleView)SetFirstPerson(!IsFirstPerson);
                if(captureCursor && frameInput.release){releasedCursor=true;Capture(false);}
                if(captureCursor && Cursor.lockState!=CursorLockMode.Locked){
                    // Regain control after a focus change without requiring a
                    // shot. An explicit Escape still waits for click or Start.
                    if(Application.isFocused && (frameInput.lockMouse || (!releasedCursor &&
                        (frameInput.move!=Vector2.zero || frameInput.gamepad)))){
                        releasedCursor=false;
                        Capture(true);
                        frameInput.fire=frameInput.pressed=false;
                    } else frameInput=new ThirdPersonInput{slot=-1};
                }
                if(discardMouseDelta && Cursor.lockState==CursorLockMode.Locked){
                    if(!frameInput.gamepad)frameInput.look=Vector2.zero;
                    discardMouseDelta=false;
                }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            }
#endif
        }
        AdvanceFrame(frameInput,Time.deltaTime);
    }
    void AdvanceFrame(ThirdPersonInput frameInput,float frameDt){
        if(!useFixedTick){
            if(hasPendingInput)ResetFrameInput();
            Step(frameInput,frameDt);
            return;
        }
        float fixedDt=1f/Mathf.Clamp(tickRate,30,120);
        if(!hasPendingInput){ pendingInput=frameInput; hasPendingInput=true; }
        else pendingInput.Accumulate(frameInput);
        tickAccumulator=Mathf.Min(tickAccumulator+frameDt,fixedDt*5f);
        // Combat is evaluated once per rendered frame. Keep the first tick's
        // button edges through catch-up, and never repeat them on a zero-tick frame.
        var frameActions=pendingInput;
        bool simulated=tickAccumulator>=fixedDt;
        while(tickAccumulator>=fixedDt){
            tickAccumulator-=fixedDt;
            previousTickPosition=transform.position;
            havePreviousTick=true;
            Step(pendingInput,fixedDt);
            pendingInput.ClearEdges();
        }
        if(simulated){
            input=frameActions;
            input.tick=SimTick;
        } else {
            input.ClearEdges();
            input.fire=false;
        }
        // Interpolate the view between completed physics steps. Mouse look
        // is displayed immediately, even before the next simulation tick.
        var delta=previousTickPosition-transform.position;
        renderOffset=havePreviousTick && delta.sqrMagnitude<.25f && !Traversing
            ? delta*(1-tickAccumulator/fixedDt) : Vector3.zero;
        if(strideTurn && controlMode==ThirdPersonControlMode.Local && body.transform!=transform)
            strideTurn.renderOffset=renderOffset;
    }
    public void Step(ThirdPersonInput i,float dt){
        SimTick++;
        i.tick=SimTick;
        i.move=Vector2.ClampMagnitude(i.move,1);
        if(i.move.sqrMagnitude<.0025f)i.move=Vector2.zero;
        input=i;
        if(!cc)cc=GetComponent<CharacterController>();
        if(i.swap)side=-side;
        if(combat && proneTime<=0 && !Traversing){
            if(i.slot>=0){ combat.Equip(i.slot); fireBuffer=0; }
            else if(i.cycle!=0){ combat.Cycle(i.cycle); fireBuffer=0; }
        }
        float lookTurn=i.look.x*cameraSettings.sensitivity;
        yaw+=lookTurn;
        pitch=Mathf.Clamp(pitch-i.look.y*cameraSettings.sensitivity,-55,70);
        // Carry the contact point through translation and rotation. Measure
        // player velocity afterwards so the platform never drives the gait.
        RideSupport();
        Vector3 previousPosition = transform.position;
        dt = Mathf.Max(0,dt);
        pendingCombatDt += dt;
        cooldown = Mathf.Max(0,cooldown-dt);
        elapsed += dt;
        tapAge += dt;
        bool pressed = i.sprint && !sprintHeld;
        sprintHeld = i.sprint;
        var face = Quaternion.Euler(0,yaw,0);
        Vector3 wish = face * new Vector3(i.move.x,0,i.move.y);
        bool moving = wish.sqrMagnitude > 0;
        // A CharacterController can return Below for a non-walkable face.
        // Only a surface supporting the lower sphere can trigger a slip.
        Vector3 slopeNormal = Vector3.up;
        OnSteepSlope = !Traversing && vertical<=0 && SteepSupport(out slopeNormal);
        bool grounded = cc.isGrounded && !OnSteepSlope;
        proneTime=Mathf.Max(0,proneTime-dt);
        if(diving){
            diveElapsed+=dt;
            if(proneTime<=0){
                diving=diveAirborne=diveLanded=false;
            }
        }
        bool slideBtn = i.crouch;
        bool diveBtn = i.prone;
        // The prone edge can arrive as Shift is released or during automatic tac sprint.
        bool sprintToProne = i.sprint || IsSprinting || IsTacticalSprinting;
        if(slideDiveBehavior==ThirdPersonSlideDiveBehavior.SlideOnly && diveBtn && sprintToProne && !prone && !crouched){
            slideBtn=true; diveBtn=false;
        } else if(slideDiveBehavior==ThirdPersonSlideDiveBehavior.DiveOnly && slideBtn && sprintToProne && !prone && !crouched){
            diveBtn=true; slideBtn=false;
        }
        bool riseLow=prone && slideBtn;
        if((diveBtn || riseLow) && grounded && !InAction && proneTime<=0 &&
            (!prone || Clear(transform.position,riseLow?1.12f:1.82f))){
            crouchTransition=riseLow || crouched;
            diving=!prone && sprintToProne && i.move.y>.5f && !crouched;
            prone=!prone;
            crouched=lastCrouch=riseLow;
            stanceTime=turnTime=0;
            proneTime=diving?diveDuration:.55f;
            if(diving){
                travel=moving ? wish.normalized : face*Vector3.forward;
                diveEntrySpeed=Mathf.Min(tacticalSpeed*1.15f,Mathf.Max(diveMinSpeed,horizontal.magnitude*diveSpeedBoost));
                horizontal=travel*diveEntrySpeed;
                vertical=diveJumpSpeed;
                diveAirborne=diveJumpSpeed>0;
                diveLanded=!diveAirborne;
                diveElapsed=0;
                IsTacticalSprinting=false;
            }
        }
        if(InAction || OnSteepSlope || crouched || LowPose){
            jumpBuffer=edgeGrace=slideBuffer=0;
        } else {
            edgeGrace=grounded ? .09f : Mathf.Max(0,edgeGrace-dt);
            jumpBuffer=i.jump ? .15f : Mathf.Max(0,jumpBuffer-dt);
            if(grounded) slideBuffer=Mathf.Max(0,slideBuffer-dt);
            else if(i.crouch || i.slide) slideBuffer=slideBufferTime;
            else slideBuffer=Mathf.Max(0,slideBuffer-dt);
        }
        if (OnSteepSlope && InAction) EndAction();
        if (!OnSteepSlope) slipSpeed=0;
        if (grounded || OnSteepSlope) {
            catchDuringJump=false;
            slideLaunched=false;
        }
        bool consumed = false;

        // Avoid a whole extra tick when accumulated float time falls just short.
        if (InAction && elapsed + .00001f >= duration) {
            if (moveSpecial=="Grab") {
                cc.Move(hangPoint-transform.position);
                if ((transform.position-hangPoint).sqrMagnitude < .025f && ledge)
                    Begin("Hang",float.PositiveInfinity);
                else EndAction();
            } else {
                if (Traversing) cc.Move(to-transform.position);
                EndAction();
            }
        }

        // These are fresh presses, so the slide entry itself cannot cancel it.
        if (Sliding &&
            (slideBtn || pressed || i.jump || i.slide) && Clear(transform.position,1.82f)) {
            EndAction();
            crouched=false;
            consumed=true;
            if(refillTacticalOnSlideCancel) TacticalCharge=1f;
            if (i.jump && grounded) {
                Jump();
                slideLaunched=true;
            }
        }
        shimmy=0;
        if (moveSpecial=="Hang") {
            if (!ledge || i.crouch || i.prone || i.slide || Vector3.Dot(wish,travel)<-.5f) {
                EndAction();
                horizontal=-travel*1.5f;
                vertical=-1;
                consumed=true;
            } else if (i.jump && Clear(to,1.82f) && Clear(hangPoint+Vector3.up*1.55f,1.82f)) {
                from=transform.position;
                Begin("Climb",.9f);
            } else if(Mathf.Abs(i.move.x)>.4f) {
                // Probe ahead of the leading hand and stop at a corner or gap.
                var right=Vector3.Cross(Vector3.up,travel);
                int sign=i.move.x>0?1:-1;
                var shift=right*(sign*ShimmySpeed*dt);
                var ahead=ledgeLip+shift+right*(sign*.28f);
                if(Physics.Raycast(ahead-travel*.30f-Vector3.up*.12f,travel,out var wall,.36f,environment,QueryTriggerInteraction.Ignore)
                    && Vector3.Dot(wall.normal,travel)<-.95f
                    && Physics.Raycast(ahead+travel*.10f+Vector3.up*.10f,Vector3.down,out var rim,.18f,environment,QueryTriggerInteraction.Ignore)
                    && rim.normal.y>.85f && Mathf.Abs(rim.point.y-ledgeLip.y)<.032f
                    && Clear(hangPoint+shift,1.82f) && Clear(to+shift,1.82f)){
                    hangPoint+=shift;
                    ledgeLip+=shift;
                    to+=shift;
                    ledge=rim.collider;
                    shimmy=sign;
                }
            }
        }
        if (!InAction && !consumed && !LowPose) {
            // Allow C just after releasing Shift while still carrying sprint momentum.
            bool sprintIntent=i.sprint || IsTacticalSprinting || (sprintGrace>0 && horizontal.magnitude>walk);
            bool bufferedSlide = slideBuffer>0 && grounded && moving && !i.aim && !crouched &&
                (sprintIntent || horizontal.magnitude>walk) && vertical>-heavyLandingSpeed;
            bool slide = (slideBtn && moving && sprintIntent && !i.aim && !crouched) || bufferedSlide;
            if (slideBtn && grounded && !slide) crouched=!crouched;
            if (!crouched && cc.height<1.7f && !Clear(transform.position,1.82f)) crouched=true;
            if (!OnSteepSlope) {
                if (cooldown<=0 && grounded && (i.dodge || (!i.jump && (slide || (i.slide && moving))))) {
                    slideBuffer=0;
                    travel=moving ? wish.normalized : face*Vector3.forward;
                    slideEntrySpeed=horizontal.magnitude;
                    loadoutSlide=slideSettings.useLoadoutSlide;
                    // Carry the incoming speed into the slide.
                    slideCruise=Mathf.Min(slideSettings.cruiseSpeed,Mathf.Max(walk,slideEntrySpeed));
                    slideFraming=sprintBlend;
                    float slideLength=Mathf.Max(.25f,slideSettings.duration)*
                        (slideSettings.tacticalPads ? Mathf.Max(1f,slideSettings.tacticalPadsDurationMultiplier) : 1f);
                    Begin(i.dodge ? "DiveRoll_"+Direction(i.move) : "RunningSlide4UE5",
                        i.dodge ? 1.25f : slideLength);
                } else if (jumpBuffer>0 && edgeGrace>0 && !crouched) {
                    if (!grounded || cooldown>0 || !moving || !Traverse(wish.normalized)) Jump();
                } else if (grounded && landTime>0 && moving && i.jumpHeld && !crouched) {
                    // Repeat only on touchdown. Grabbing and climbing still
                    // require their normal approach and a fresh climb press.
                    Jump();
                }
            }
            // A jump may start outside reach. Check again while approaching
            // the lip, without requiring a second Space press in midair.
            if (!grounded && !InAction && !crouched && !OnSteepSlope) {
                if (catchDuringJump && transform.position.y < takeoffY-.15f)
                    catchDuringJump=false;
                Vector3 approach=moving ? wish.normalized : face*Vector3.forward;
                if (catchDuringJump)
                    Traverse(approach, true, moving ? 1.05f : .65f);
                else if (i.jump && moving && cooldown<=0)
                    Traverse(approach);
            }
        }

        bool sidearm=moveSpecial=="Hang" && shimmy==0 && combat && combat.Body=="Pistol";
        drawTime=sidearm ? Mathf.Min(.24f,drawTime+dt) : Mathf.Max(0,drawTime-dt*2.5f);
        bool slideAim=Sliding && i.aim;
        IsTacStance=slideAim && !slideSettings.tacticalPads && combat && combat.current<combat.items.Length;
        aiming = i.aim && (!InAction || sidearm || (slideAim && slideSettings.tacticalPads));
        bool fireRequested=i.fire || i.pressed;
        if(fireRequested) fireHoldTimer=.18f;
        else fireHoldTimer=Mathf.Max(0,fireHoldTimer-dt);
        bool firingHeld=fireRequested || fireHoldTimer>0 || fireBuffer>0;
        // Only plant a stationary landing. Steering, sprinting and jump chains
        // keep the incoming velocity and use normal ground/air acceleration.
        if(landTime>0 && landTime==landLength && !moving && grounded && !InAction && vertical<=0){
            horizontal=Vector3.zero;
            recoveryRemaining=0;
        }
        bool wasTac=IsTacticalSprinting;
        bool wasSprint=IsSprinting;
        // The unarmed tree covers the full forward cone, including keyboard diagonals.
        bool unarmedSprint = !combat || combat.current>=combat.items.Length;
        bool tacDirection = i.move.y>.5f && (unarmedSprint
            ? Mathf.Abs(i.move.x)<=i.move.y+.001f : Mathf.Abs(i.move.x)<.4f*i.move.y);
        bool autoSprint = autoTacSprint && tacDirection && TacticalCharge>.05f;
        bool wantSprint = i.sprint || autoSprint;
        IsSprinting = !LowPose && moving && wantSprint && !aiming && !firingHeld && !crouched && !InAction && grounded && vertical<=0;
        sprintGrace=IsSprinting ? .12f : InAction || !grounded || !moving || aiming || crouched || LowPose
            ? 0f : Mathf.Max(0,sprintGrace-dt);
        bool canTac = IsSprinting && tacDirection &&
            !firingHeld && !i.reload && (!combat || !combat.Reloading);
        if (autoTacSprint && canTac && !consumed && TacticalCharge>.05f) {
            IsTacticalSprinting=true;
        } else if (pressed) {
            if (canTac && !consumed && tapAge<=tacDoubleTapWindow && TacticalCharge>.05f) {
                IsTacticalSprinting=true;
                tapAge=1;
            } else tapAge=0;
        }
        if (!canTac) IsTacticalSprinting=false;
        float tacSpeedMult = combat ? combat.TacSprintSpeedMultiplier : 1f;
        float tacDurMult = combat ? combat.TacSprintDurationMultiplier : 1f;
        if (IsTacticalSprinting) {
            TacticalCharge=Mathf.Max(0,TacticalCharge-dt/Mathf.Max(.1f,tacticalDuration*tacDurMult));
            if (TacticalCharge<=0) IsTacticalSprinting=false;
        } else if (grounded && !InAction) TacticalCharge=Mathf.Min(1,TacticalCharge+dt/Mathf.Max(.1f,tacticalRecharge));

        // Distinct weapon-class sprint-to-fire and tac-sprint-to-fire delays.
        float stfDelay=combat ? combat.SprintToFireDelay : 0;
        float tacDelay=combat ? combat.TacSprintToFireDelay : 0;
        if(IsTacticalSprinting){
            sprintToFireRemaining=Mathf.Max(sprintToFireRemaining,tacDelay);
            fireBuffer=0;
        } else if(IsSprinting){
            sprintToFireRemaining=Mathf.Max(sprintToFireRemaining,stfDelay);
            fireBuffer=0;
        } else {
            sprintToFireRemaining=Mathf.Max(0,sprintToFireRemaining-dt);
        }
        if(wasTac && !IsTacticalSprinting && !InAction && !LowPose && grounded){
            float ease=Mathf.Max(.18f,tacDelay);
            recoveryVelocity=horizontal;
            recoveryRemaining=recoveryDuration=ease;
        }
        if(i.pressed && (wasTac || wasSprint || sprintToFireRemaining>0))
            fireBuffer=Mathf.Max(fireBuffer,sprintToFireRemaining+.06f);
        else fireBuffer=Mathf.Max(0,fireBuffer-dt);
        if(Traversing || (InAction && !Sliding) || diving) fireBuffer=0;

        float h = diving && !diveLanded && diveElapsed<.28f ? 1.12f :
            LowPose ? Mathf.Max(.78f,2*cc.radius+.04f) : crouched || (InAction && !Traversing) ? 1.12f : 1.82f;
        if (!Mathf.Approximately(cc.height,h)) {
            cc.height=h;
            cc.center=Vector3.up*(h*.5f);
        }
        if (Traversing) {
            FollowPath();
            face=Quaternion.LookRotation(travel);
        } else if (OnSteepSlope) {
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, slopeNormal);
            slipSpeed = Mathf.Min(10f, slipSpeed + gravity * downhill.magnitude * dt);
            Vector3 tangent = Vector3.Cross(Vector3.up, slopeNormal).normalized;
            float across = Mathf.MoveTowards(Vector3.Dot(horizontal, tangent),
                Vector3.Dot(wish, tangent) * lowSpeed, acceleration * dt);
            Vector3 slip = downhill.normalized * slipSpeed + tangent * across;
            horizontal = Vector3.ProjectOnPlane(slip, Vector3.up);
            vertical = slip.y;
            cc.Move((slip - slopeNormal * .55f) * dt);
        } else {
            // isGrounded still describes the previous Move on the launch tick.
            // Keep the air sprint target through takeoff, including chained hops.
            bool airborne=!grounded || vertical>0;
            float speed = LowPose ? proneSpeed : crouched ? lowSpeed : IsTacticalSprinting ? tacticalSpeed*tacSpeedMult :
                IsSprinting || (airborne && wantSprint && !aiming) ? run :
                i.jog && !aiming ? Mathf.Lerp(walk,run,.5f) : walk;
            if (InAction) {
                if (Sliding) {
                    // Rotate on the ground plane. Interpolating velocity vectors
                    // would make turns lose speed and reversals stop completely.
                    if (moving && slideSettings.steeringRate>0) {
                        float delta=Vector3.SignedAngle(travel,wish,Vector3.up);
                        float limit=slideSettings.steeringRate*dt;
                        float turn=Mathf.Clamp(delta,-limit,limit);
                        travel=(Quaternion.AngleAxis(turn,Vector3.up)*travel).normalized;
                    }
                    float entry = Mathf.Clamp(slideSettings.entryTime,.01f,duration*.5f);
                    float t = Mathf.SmoothStep(0,1,(elapsed+.5f*dt)/entry);
                    horizontal = travel*Mathf.Lerp(slideEntrySpeed,slideCruise,t);
                } else horizontal=travel*Mathf.Lerp(4.5f,.75f,elapsed/duration);
            } else if (proneTime>0) {
                if(diving){
                    if(diveAirborne)
                        horizontal=travel*Mathf.Lerp(diveEntrySpeed,diveEntrySpeed*.88f,Mathf.Clamp01(diveElapsed/.36f));
                    else
                        horizontal=Vector3.MoveTowards(horizontal,Vector3.zero,diveFriction*dt);
                } else horizontal=Vector3.zero;
            } else if (!consumed) {
                Vector3 desired=wish*speed;
                if (recoveryRemaining>0 && grounded && moving && Vector3.Dot(wish,recoveryVelocity)>0) {
                    recoveryRemaining=Mathf.Max(0,recoveryRemaining-dt);
                    float u=Mathf.SmoothStep(0,1,1-recoveryRemaining/recoveryDuration);
                    // Smooth the speed only. Turning and braking stay responsive.
                    desired=wish.normalized*Mathf.Lerp(recoveryVelocity.magnitude,desired.magnitude,u);
                } else recoveryRemaining=0;
                // When the player steers with the camera, turn grounded
                // momentum with it. Keep free-look in the air and on slides.
                if(grounded && moving && vertical<=0 && lookTurn!=0){
                    float steer=Mathf.Clamp(lookTurn,-720*dt,720*dt);
                    horizontal=Quaternion.AngleAxis(steer,Vector3.up)*horizontal;
                }
                float response=airborne ? airControl : !moving ? 1.45f :
                    Vector3.Dot(horizontal,desired)<0 ? 1.65f : 1;
                horizontal=Vector3.MoveTowards(horizontal,desired,acceleration*response*dt);
            }
            // Ground adhesion is displacement only. Never carry the downward
            // correction into free fall or count it as landing velocity.
            var deltaMove=horizontal*dt;
            if(grounded && vertical<=0){
                vertical=0;
                deltaMove.y=-GroundDrop(deltaMove,dt);
            } else {
                // Integrate the average velocity over this frame so a lower
                // frame rate doesn't shave height off takeoff.
                deltaMove.y=(vertical-.5f*gravity*dt)*dt;
                vertical-=gravity*dt;
            }
            var flags=cc.Move(deltaMove);
            if ((flags&CollisionFlags.Above)!=0 && vertical>0) vertical=0;
            if (diving && diveAirborne && diveElapsed>=.08f && cc.isGrounded && vertical<=0) {
                diveAirborne=false;
                diveLanded=true;
            }
            if(Sliding && !cc.isGrounded)EndAction();
        }
        TrackSupport();
        // Manny has one forward slide. Follow the steered path independently of camera yaw.
        if(Sliding && (!combat || combat.current>=combat.items.Length) && travel.sqrMagnitude>.001f)
            face=Quaternion.LookRotation(travel);
        FaceView(face,moving || horizontal.sqrMagnitude>.04f,dt);
        if (dt > 0) {
            // Measure capsule travel after collision response. A key held against
            // a wall should not play a full-speed run, and braking takes time.
            var local = transform.InverseTransformDirection((transform.position-previousPosition)/dt);
            Animate(new Vector2(local.x,local.z),dt);
        }
    }

    void Animate(Vector2 velocity,float dt){
        movementSpeed=velocity.magnitude;
        bool air=UpdateContact(dt);
        if(mixamo) UpdateMixamo(velocity,air,dt);
        if(!body)return;
        bool knife=combat && combat.KnifeEquipped;
        // Shared jumps and traversal still use the free-hand states.
        string group=combat && !knife ? combat.Body : "Unarmed";
        float speed=velocity.magnitude;
        float threshold=LowPose ? (wasGait?.025f:.04f) : crouched ? (wasGait?.05f:.08f) : (wasGait?.18f:.35f);
        bool moving=speed>threshold || (landTime>0 && speed>.05f && input.move.sqrMagnitude>0);
        bool unarmed=group=="Unarmed";
        // A reversal passes briefly through zero velocity. Keep the stride phase
        // through that trough, without postponing a jump or stance change.
        bool holdDirection=false;
        if(moving)gaitHold=.055f;
        else if(wasGait && input.move.sqrMagnitude>0 && gaitHold>dt){
            gaitHold-=dt;
            holdDirection=moving=true;
        } else gaitHold=0;
        string clip=BodyAction(group,moving,air);
        if(clip=="Mantle")clip=group+(to.y-from.y>1.24f ? "_MantleHigh" : "_Mantle");
        else if(clip=="Vault")clip=group+(lowVault ? "_VaultLow" : "_Vault");
        else if(clip=="RunningSlide4UE5" && (unarmed || loadoutSlide))clip=group+"_Slide";
        else if(clip=="Hang")clip=shimmy==0?"Unarmed_Hang":shimmy<0?"Unarmed_ShimmyL":"Unarmed_ShimmyR";
        else if(clip=="Climb")clip="Unarmed_Climb";
        else if(!diving && LowPose && !InAction && !OnSteepSlope && (cc.isGrounded || proneTime>0)){
            clip=group+(proneTime>0 ? (crouchTransition ? (prone?"_CrouchToProne":"_ProneToCrouch")
                : !prone?"_ProneToStand":"_StandToProne")
                : moving?"_ProneCrawl":"_ProneIdle");
        }
        UpdateAimPose(group,moving,dt);
        UpdateFootwork(velocity,knife ? "Knife" : clip,dt);
        if(clip==null){
            // Keep the walk/jog/sprint ramp until the capsule reaches a running pace.
            if(IsTacticalSprinting && moving && (!unarmed || speed>=run*.84f ||
                ((playing=="Unarmed_Tactical" || playing=="Knife_Tactical") && speed>=run*.62f))) clip=group+"_Tactical";
            else if(moving)clip=group+(crouched?"_Crouch_Walk":aiming && !unarmed?"_ADS_Walk":"_Move");
            else clip=group+"_"+(crouched?"Crouch_Idle":group=="Unarmed"?"Idle_Ready":aiming?"Idle_ADS":"Idle_Hipfire");
        }
        if(knife){
            if(prone && proneTime<=0 && combat.MeleeActive && !InAction && !air)
                clip="Knife_ProneStrike";
            else if(clip.StartsWith("Unarmed_")){
                var candidate="Knife_"+clip.Substring(8);
                if(body.HasState(0,Animator.StringToHash("Base Layer."+candidate)))clip=candidate;
            }
        }
        bool gait=clip.EndsWith("_Walk") || clip.EndsWith("_Move") || clip.EndsWith("_Tactical") || clip.EndsWith("_ProneCrawl");
        if(!strideTurn){
            strideTurn=body.GetComponent<ThirdPersonStrideTurn>();
            if(!strideTurn)strideTurn=body.gameObject.AddComponent<ThirdPersonStrideTurn>();
        }
        if(clip=="Unarmed_ProneToStand")body.SetFloat("ProneExitPhase",Mathf.Clamp01(proneTime/.55f));
        if(knife || Traversing || LowPose || (Sliding && (unarmed || loadoutSlide)) || clip.EndsWith("_Tactical"))strideTurn.SuppressRootTravel();
        if(Turning)strideTurn.SuppressTurnRoot();
        strideTurn.UpdateBank(velocity,dt,unarmed && (Sliding || (gait && IsSprinting && !LowPose && !crouched)),
            Sliding ? 4f : 8f);
        if(gait) {
            Vector2 dir=holdDirection ? strideAxis : velocity.normalized;
            if(wasGait && strideAxis.sqrMagnitude>.001f){
                // Interpolating opposite vectors through zero flips the blend
                // tree across 180 degrees in a single frame. Rotate on the circle.
                float heading=Mathf.Atan2(strideAxis.x,strideAxis.y)*Mathf.Rad2Deg;
                float target=Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg;
                float delta=Mathf.DeltaAngle(heading,target);
                float step=Mathf.Abs(delta)>135 && speed<walk ? delta : delta*(1-Mathf.Exp(-dt/.03f));
                float angleRad=(heading+step)*Mathf.Deg2Rad;
                strideAxis=new Vector2(Mathf.Sin(angleRad),Mathf.Cos(angleRad));
            } else strideAxis=wasGait ? Vector2.Lerp(strideAxis,dir,1-Mathf.Exp(-dt/.065f)) : dir;
            if(strideAxis.sqrMagnitude<.001f)strideAxis=dir;
            Vector2 axis=strideAxis.normalized;
            body.SetFloat("Strafe",axis.x);
            body.SetFloat("Forward",axis.y);
            UpdateStrideClock(axis,speed,holdDirection,unarmed,clip.EndsWith("_Tactical"),dt);
        }
        if(playing!=clip){
            bool fromSlide=playing!=null && (playing=="RunningSlide4UE5" || playing.EndsWith("_Slide"));
            bool fromJump=playing!=null && playing.Contains("_Jump_");
            bool fromTac=playing!=null && playing.EndsWith("_Tactical");
            bool toJump=clip.Contains("_Jump_");
            float blend = InAction ? .075f : fromTac ? .15f : .10f;
            if(fromJump && gait)blend=.065f;
            if (toJump) blend = fromSlide ? slideToJumpBlend : .045f;
            if (moveSpecial=="Grab") blend=.055f;
            // Finish blending before the knee contact at frame 5 of the 35-frame slide.
            if (Sliding) blend = fromJump ? jumpToSlideBlend :
                unarmed ? Mathf.Min(fromTac ? .11f : .14f, duration*5f/34f) : .14f;
            else if (fromSlide && !toJump && cc.isGrounded)
                blend=unarmed && gait ? Mathf.Lerp(.22f,.13f,Mathf.InverseLerp(walk,tacticalSpeed,speed)) : .16f;
            if(InAction && moveSpecial!="Hang") body.SetFloat("ActionRate",1f/duration);
            if(gait && wasGait){
                var source = body.IsInTransition(0) ? body.GetNextAnimatorStateInfo(0) : body.GetCurrentAnimatorStateInfo(0);
                float phase=Mathf.Repeat(source.normalizedTime,1);
                // Match the supporting foot through both tactical entry and recovery.
                if (clip.EndsWith("_Tactical") || fromTac)
                    body.CrossFade("Base Layer."+clip,.22f,0,phase);
                else body.CrossFade("Base Layer."+clip,.13f,0,phase);
            } else {
                body.CrossFadeInFixedTime("Base Layer."+clip,blend,0,0);
            }
            playing=clip;
        }
        wasGait=gait;
    }
    void UpdateStrideClock(Vector2 axis,float speed,bool holdDirection,bool unarmed,bool tactical,float dt){
        // Median sole speeds sampled from the shared directional loops in m/s.
        // Blend toward a longer stride before increasing the playback rate.
        float sideways=Mathf.InverseLerp(.70f,1,Mathf.Abs(axis.x));
        float forward=Mathf.Clamp01(axis.y);
        float walkStride=Mathf.Lerp(1.85f,1.35f,sideways);
        float jogStride=Mathf.Lerp(2.9f,4.45f,forward)+.45f*sideways;
        float sprintStride=Mathf.Lerp(3f,5.35f,Mathf.Clamp01(forward/.7f))+.9f*sideways;
        float jog=Mathf.Max(walk+.1f,(walk+run)*.5f);
        // Keep the Fresh COD walk cycle at walking speed. Blending in the jog early cancels foot lift.
        float mix=speed<jog ? .5f*Mathf.InverseLerp(walk,jog,speed) :
            .5f+.5f*Mathf.InverseLerp(jog,run,speed);
        if(!holdDirection)body.SetFloat("JogBlend",mix,wasGait ? .035f : 0,dt);
        mix=body.GetFloat("JogBlend");
        float stride=LowPose ? .85f : crouched ? Mathf.Lerp(1f,1.27f,forward)-.16f*sideways :
            aiming && !unarmed ? walkStride : tactical ? (unarmed ? 8.15f : 7.2f) :
            mix<.5f ? Mathf.Lerp(walkStride,jogStride,mix*2) : Mathf.Lerp(jogStride,sprintStride,mix*2-1);
        body.SetFloat("GaitRate",Mathf.Clamp(speed/stride,.22f,1.65f),wasGait ? .035f : 0,dt);
    }
    static string Direction(Vector2 v){
        if(Mathf.Abs(v.x)>Mathf.Abs(v.y))return v.x>0?"R":"L";
        return v.y<0?"B":"F";
    }
    int mantleWeapon=-1;
    float drawTime;
    void RestoreMantleWeapon(){
        drawTime=0;
        if(combat){
            combat.SetStowed(false);
            if(mantleWeapon>=0)combat.Equip(mantleWeapon);
        }
        mantleWeapon=-1;
    }
    void Begin(string name,float seconds){
        var prevAction=ActionId;
        if((name=="Mantle" || name=="Grab") && combat && combat.current<combat.items.Length &&
            combat.Body=="Rifle"){
            int pistol=System.Array.FindIndex(combat.items,item=>item.label=="Pistol");
            if(pistol>=0){
                mantleWeapon=combat.current;
                combat.Equip(pistol);
            }
        }
        jumpBuffer=edgeGrace=0;
        recoveryRemaining=0;
        catchDuringJump=false;
        moveSpecial=name;
        duration=seconds;
        elapsed=0;
        var nextAction=ActionId;
        if(!suppressEffects && prevAction!=nextAction) OnActionChanged?.Invoke(prevAction,nextAction);
    }
    void EndAction(){
        var prevAction=ActionId;
        if(Traversing){
            RestoreMantleWeapon();
            if((moveSpecial=="Vault" || moveSpecial=="Mantle" || moveSpecial=="Climb") &&
                (transform.position-to).sqrMagnitude<.04f){
                var wish=Quaternion.Euler(0,yaw,0)*new Vector3(input.move.x,0,input.move.y);
                horizontal=travel*Mathf.Max(0,Vector3.Dot(wish,travel))*(moveSpecial=="Vault"?walk:Mathf.Min(walk,1.2f));
                LastLanding="Soft";
            }
            vertical=0;
        }
        if(moveSpecial=="RunningSlide4UE5"){
            recoveryVelocity=horizontal;
            recoveryRemaining=recoveryDuration=Mathf.Max(.05f,slideSettings.recoveryTime);
        }
        moveSpecial="";
        cooldown=.18f;
        if(!suppressEffects && prevAction!=ThirdPersonAction.None) OnActionChanged?.Invoke(prevAction,ThirdPersonAction.None);
    }
    float GroundDrop(Vector3 step,float dt){
        float stick=Mathf.Min(.04f,2*dt);
        float reach=Mathf.Min(.4f,Mathf.Max(step.magnitude+.035f,cc.stepOffset));
        Vector3 feet=transform.position+step;
        // The bottom sphere rests above the plane under its centre on a ramp.
        // Include that clearance in probe length, never in allowed step depth.
        float minUp=Mathf.Max(.1f,Mathf.Cos(cc.slopeLimit*Mathf.Deg2Rad)-.001f);
        if(!Physics.Raycast(feet+Vector3.up*cc.radius,Vector3.down,out var hit,
                (cc.radius+cc.skinWidth)/minUp+reach,environment,QueryTriggerInteraction.Ignore)
            || hit.normal.y<minUp)
            return Mathf.Min(stick,gravity*dt*dt);
        float drop=feet.y-hit.point.y+cc.radius-(cc.radius+cc.skinWidth)/hit.normal.y;
        return drop>reach ? stick : Mathf.Clamp(drop+.015f,stick,reach);
    }
    bool SteepSupport(out Vector3 normal){
        normal=Vector3.up;
        float radius=cc.radius;
        Vector3 center=transform.position+Vector3.up*radius;
        // A vertical ray avoids the interpolated edge normals returned by
        // sphere casts on stairs. Check perpendicular distance to the plane.
        if(!Physics.Raycast(center+Vector3.up*.08f,Vector3.down,out var hit,1.6f,environment,
                QueryTriggerInteraction.Ignore))return false;
        float up=hit.normal.y;
        if(up<.1f || up>=Mathf.Cos(cc.slopeLimit*Mathf.Deg2Rad)-.001f)return false;
        float separation=(hit.distance-.08f)*up-radius;
        if(separation>cc.skinWidth+.035f || separation<-.10f)return false;
        // Beyond a crest the ray can see the ramp's back face while the
        // capsule is already moving away. Don't reset sprint speed to a slip.
        if(Vector3.Dot(horizontal,hit.normal)+vertical*up>.1f)return false;
        normal=hit.normal;
        return true;
    }
    bool Clear(Vector3 p,float h){
        float r=cc.radius-.02f;
        return !Physics.CheckCapsule(p+Vector3.up*(r+.05f),p+Vector3.up*(h-r),r,environment,QueryTriggerInteraction.Ignore);
    }

    bool Traverse(Vector3 f, bool catchOnly=false, float reach=1.05f){
        Vector3 p=transform.position;
        const QueryTriggerInteraction ignore=QueryTriggerInteraction.Ignore;
        float probeHeight=catchOnly ? .85f : .43f;
        if(!Physics.Raycast(p+Vector3.up*probeHeight,f,out var front,reach,environment,ignore))return false;
        if(Mathf.Abs(front.normal.y)>.3f)return false;
        Vector3 inward=-Vector3.ProjectOnPlane(front.normal,Vector3.up).normalized;
        Vector3 edge=new Vector3(front.point.x,p.y,front.point.z);
        if(!Physics.Raycast(edge+inward*.12f+Vector3.up*2.25f,Vector3.down,out var top,2f,environment,ignore))return false;
        float rise=top.point.y-p.y;
        if(rise<.45f || rise>2.1f || top.normal.y<.75f)return false;
        // Classify against takeoff height, but measure reach from the current
        // feet. Otherwise a high ledge becomes a mantle near the jump apex.
        bool high=rise>=1.6f || (catchOnly && top.point.y-takeoffY>=1.6f);
        if(catchOnly && (!high || Vector3.Dot(f,inward)<.45f))return false;
        edge.y=top.point.y;
        Vector3 landing=edge+inward*.46f;
        bool vault=!high && rise<1f;
        // Cross narrow obstacles only if there is ground and standing room beyond.
        if(!high && rise<=1.2f && Physics.Raycast(edge+inward*1.4f+Vector3.up*.18f,Vector3.down,out var far,
                rise+.5f,environment,ignore) && far.point.y<edge.y-.25f && far.normal.y>.75f &&
                Clear(far.point,1.82f)){
            landing=far.point;
            vault=true;
        } else if(!Physics.Raycast(landing+Vector3.up*.12f,Vector3.down,out var surface,.24f,environment,ignore)
                  || surface.normal.y<.75f)return false;
        else landing=surface.point;
        var across=Vector3.Cross(Vector3.up,inward);
        bool Supported(float side){
            var origin=edge+inward*.10f+across*side+Vector3.up*.10f;
            return Physics.Raycast(origin,Vector3.down,out var rim,.18f,environment,ignore)
                && rim.normal.y>.75f && Mathf.Abs(rim.point.y-edge.y)<.065f;
        }
        if(!Supported(-.30f) || (high && !Supported(.27f)))return false;
        hangPoint=edge-inward*.49f-Vector3.up*1.55f;
        if(high && !Clear(hangPoint,1.82f))return false;
        if(!high && (!Clear(landing,1.82f) || !Clear(p+Vector3.up*rise,1.82f)))return false;
        travel=inward;
        lowVault=vault && rise<.83f;
        ledgeLip=edge;
        ledge=top.collider;
        from=p;
        to=landing;
        crest=edge.y+.06f;
        float seconds=high ? Mathf.Lerp(.26f,.36f,Mathf.Clamp01(Vector3.Distance(p,hangPoint)/.78f))
            : vault ? Mathf.Lerp(.57f,.74f,Mathf.InverseLerp(.45f,1.2f,rise))
            : Mathf.Lerp(.73f,.96f,Mathf.InverseLerp(1,1.6f,rise));
        Begin(high?"Grab":vault?"Vault":"Mantle",seconds);
        return true;
    }
    void FollowPath(){
        float t=Mathf.Clamp01(elapsed/duration);
        Vector3 goal;
        if(moveSpecial=="Hang")goal=hangPoint;
        else if(moveSpecial=="Grab"){
            // Keep the jump tangent on entry and finish at rest on the ledge.
            goal=Vector3.Lerp(from,hangPoint,Mathf.SmoothStep(0,1,t));
            goal.y+=Mathf.Clamp(vertical*duration,-.65f,.95f)*t*(1-t)*(1-t);
        }
        else if(moveSpecial=="Vault" || moveSpecial=="Mantle"){
            // Approach the face during takeoff. Keep the upright capsule clear
            // of the lip while the animated legs tuck up over it.
            bool over=to.y<crest-.2f;
            float lift=moveSpecial=="Vault" ? .42f : .52f;
            float approach=Mathf.Max(0,Vector3.Dot(ledgeLip-from,travel)-cc.radius-cc.skinWidth);
            var near=from+travel*approach;
            goal=t<lift ? Vector3.Lerp(from,near,Mathf.SmoothStep(0,1,t/lift))
                        : Vector3.Lerp(near,to,Mathf.SmoothStep(0,1,Mathf.InverseLerp(lift,over?.90f:1,t)));
            goal.y=Mathf.Lerp(from.y,crest,Mathf.Sin(Mathf.Min(1,t/lift)*Mathf.PI*.5f));
            if(t>.68f)goal.y=Mathf.Lerp(crest,to.y,Mathf.SmoothStep(0,1,(t-.68f)/.32f));
        }
        else {
            float lift=moveSpecial=="Climb"?.5f:.35f;
            bool over=to.y<crest-.2f;
            float across=Mathf.InverseLerp(lift,over?.80f:1,t);
            goal=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,across));
            goal.y=Mathf.Lerp(from.y,crest,Mathf.SmoothStep(0,1,t/lift));
            if(t>.8f)goal.y=Mathf.Lerp(crest,to.y,Mathf.SmoothStep(0,1,(t-.8f)*5));
        }
        cc.Move(goal-transform.position);
        horizontal=Vector3.zero;
        if(moveSpecial!="Grab")vertical=0;
    }
    void LateUpdate(){
        FitTraversalPose();
        // Use the same interpolated pivot as the camera, including frames between ticks.
        if(mixamo && controlMode==ThirdPersonControlMode.Local)
            mixamo.transform.position=transform.position+renderOffset;
        if(controlMode!=ThirdPersonControlMode.Local || !view)return;
        PositionCamera(Time.deltaTime);
        if(combat){
            bool hanging=drawTime>0;
            combat.SetStowed((combat.KnifeEquipped && Traversing) || moveSpecial=="Vault" || moveSpecial=="Grab" || (moveSpecial=="Hang" && drawTime<.08f) || moveSpecial=="Climb");
            var flatLook=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up);
            bool facingLedge=flatLook.sqrMagnitude<.001f || Vector3.Dot(flatLook.normalized,travel)>.10f;
            bool ready=drawTime>=.24f && facingLedge;
            bool allowed=ready || Sliding || (!InAction && proneTime<=0 && !IsTacticalSprinting);
            var tickInput=input;
            if(fireBuffer>0 && sprintToFireRemaining<=0f && allowed && !IsTacticalSprinting){
                tickInput.pressed=true;
                tickInput.fire=true;
            }
            bool canFire=sprintToFireRemaining<=0f && !IsTacticalSprinting;
            float combatDt = pendingCombatDt;
            pendingCombatDt = 0f;
            combat.Tick(tickInput,view,allowed,aiming,prone,crouched,hanging,movementSpeed,
                canFire,IsTacStance,slideSettings.tacStanceCant,slideSettings.tacStanceSpreadFactor,combatDt);
            if(IsFirstPerson)firstPerson.Pose(Time.deltaTime,input,movementSpeed,vertical,cc.isGrounded,aimBlend,crouched);
            if(fireBuffer>0 && canFire && allowed) fireBuffer=0;
        }
    }

    void PositionCamera(float dt){
        var settings=cameraSettings;
        // Smooth framing independently of look input so the reticle stays responsive.
        float targetAim = aiming ? 1f : IsTacStance ? .5f : 0f;
        aimBlend = Mathf.MoveTowards(aimBlend, targetAim, dt * 6.5f);
        // Keep the lens and boom fixed through the slide. Carry that framing
        // into recovery so returning to sprint doesn't cause a second zoom.
        float framing = IsSprinting ? Mathf.InverseLerp(walk,run,movementSpeed) : 0;
        if (Sliding) framing=slideFraming;
        else if (recoveryRemaining>0 && IsSprinting)
            framing=Mathf.Lerp(slideFraming,1,Mathf.SmoothStep(0,1,1-recoveryRemaining/recoveryDuration));
        sprintBlend = Mathf.MoveTowards(sprintBlend, framing, dt * 4.5f);
        shoulderBlend = Mathf.MoveTowards(shoulderBlend, settings.leftShoulder ? -side : side, dt * 8f);
        float aim = Mathf.SmoothStep(0, 1, aimBlend);
        float sprint = Mathf.SmoothStep(0, 1, sprintBlend);
        float lateral = Mathf.Lerp(settings.shoulder, settings.aimShoulder, aim) * Mathf.SmoothStep(-1,1,(shoulderBlend+1)*.5f);
        float depth = Mathf.Lerp(Mathf.Lerp(settings.distance, settings.sprintDistance, sprint), settings.aimDistance, aim);
        float height = settings.height * cc.height/1.82f + aim * .065f;
        if(IsFirstPerson)height=cc.height-(LowPose?.23f:.16f);
        if(drawTime>0)height=Mathf.Max(height,1.84f+aim*.065f);
        if (Sliding) {
            // Follow the crouch and rise of the pose, not the instantaneous
            // change in collider height. Stay low under a ceiling.
            float phase=Mathf.Clamp01(elapsed/duration);
            float lower=Mathf.SmoothStep(0,1,phase/.26f);
            float rise=phase>.58f && Clear(transform.position,1.82f)
                ? Mathf.SmoothStep(0,1,(phase-.58f)/.42f) : 0;
            height=IsFirstPerson ? Mathf.Lerp(1.66f,.91f,lower*(1-rise)) :
                settings.height-settings.slideDrop*lower*(1-rise);
        }
        if(dt>0)camHeight = Mathf.SmoothDamp(camHeight,height,ref cameraHeightVelocity,.11f,3f,dt);
        Vector3 pivot=transform.position+renderOffset;
        bool grounded=cc.isGrounded && !InAction && !OnSteepSlope && vertical<=0;
        if(dt>0 && grounded && trackingGround && Mathf.Abs(cameraGround-pivot.y)<.45f)
            cameraGround=Mathf.SmoothDamp(cameraGround,pivot.y,ref cameraGroundVelocity,.065f,12,dt);
        else { cameraGround=pivot.y; cameraGroundVelocity=0; }
        trackingGround=grounded;
        pivot.y=cameraGround+camHeight;
        Vector2 look=hasPendingInput ? pendingInput.look*settings.sensitivity : Vector2.zero;
        float viewPitch=Mathf.Clamp(pitch-look.y,-55,70);
        float viewYaw=yaw+look.x;
        // Keep recoil out of the shoulder boom and its collision sweep.
        var rot=Quaternion.Euler(viewPitch,viewYaw,0);
        Vector3 offset = IsFirstPerson ? Vector3.zero : rot * new Vector3(lateral, 0, -depth);
        // Pull in immediately at obstacles, then ease back out when clear.
        float limit = 1f;
        if(!IsFirstPerson && Physics.SphereCast(pivot,.16f,offset.normalized,out var hit,offset.magnitude,environment,QueryTriggerInteraction.Ignore))
            limit = Mathf.Max(.02f, hit.distance-.035f)/offset.magnitude;
        cameraReach = Mathf.Min(limit, Mathf.MoveTowards(cameraReach, 1f, dt*3.5f));
        if(combat && settings.cameraRecoil>0){
            float kick=Mathf.Clamp01(settings.cameraRecoil);
            rot=Quaternion.Euler(viewPitch-combat.Kick*kick,viewYaw+combat.SideKick*kick,0);
        }
        view.transform.SetPositionAndRotation(pivot+offset*cameraReach,rot);
        view.fieldOfView = Mathf.Lerp(Mathf.Lerp(settings.hipFov,settings.sprintFov,sprint),settings.aimFov,aim);
    }
}
}
