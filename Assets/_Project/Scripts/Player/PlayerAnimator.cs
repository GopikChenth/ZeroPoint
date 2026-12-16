using UnityEngine;
using UnityEngine.Rendering;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Drives the character's Animator from PlayerMotor / input and keeps the visible body smooth.
    /// Movement runs at a fixed tick, so the body is placed at the motor's interpolated position every frame
    /// (before the Animator runs, so foot IK raycasts from the right spot).
    /// </summary>
    [DefaultExecutionOrder(50)] // after PlayerMotor has ticked this frame
    public class PlayerAnimator : MonoBehaviour
    {
        public enum RootMotionMode
        {
            [Tooltip("Animation never moves the player.")]
            Off,
            [Tooltip("Only states tagged 'RootMotion' (vaults, melee...) move the player.")]
            ActionsOnly,
        }

        public PlayerMotor motor;
        public PlayerInputReader input;
        public PlayerCameraRig cameraRig;
        public Animator animator;
        [Tooltip("The character model (Animator object). Moved to the smoothed position every frame.")]
        public Transform model;

        public enum FacingMode
        {
            [Tooltip("Body always faces where the camera looks (shooter strafing).")]
            FaceCamera,
            [Tooltip("Body turns to face the direction it moves; the camera orbits freely.")]
            FaceMovement,
        }

        [Header("Root motion")]
        public RootMotionMode rootMotionMode = RootMotionMode.ActionsOnly;

        [Header("Facing (third person; first person always faces the camera)")]
        public FacingMode thirdPersonFacing = FacingMode.FaceMovement;
        [Tooltip("Seconds to turn towards the move direction.")]
        public float turnSmoothTime = 0.1f;
        public float maxTurnSpeed = 900f;

        /// <summary>World yaw the body is facing (degrees).</summary>
        public float FacingYaw => _facingYaw;

        public const float TacticalBlendSpeed = 6.6f;
        public const float JogBlendSpeed = 5f;
        public const float CrouchBlendSpeed = 2.6f;
        static readonly int BodySet = Animator.StringToHash("BodySet");

        int BodyMotionSet()
        {
            if (cameraRig && cameraRig.viewMode == PlayerCameraRig.ViewMode.FirstPerson) return 0;
            if (input.SelectedSlot == EquipmentSlot.Melee) return 1;
            if (input.SelectedSlot == EquipmentSlot.Secondary && input.Secondary == SecondaryType.Pistol) return 3;
            return 2; // Primary and launcher use the two-handed set.
        }

        [Header("Blend tree speeds (m/s) - filled in by the setup tool")]
        public float standForwardTop = 5.2f;   // sprint
        public float standRunTop = 3.3f;       // run forward
        public float standBackTop = 3.0f;
        public float standSideTop = 4.3f;
        public float crouchTop = 1.1f;

        [Header("Traversal clips (lengths filled in by the setup tool, 0 = placeholder pose)")]
        public float vaultClipLength;
        public float mantleClipLength;
        public float ledgeClimbClipLength;

        [Header("Feel")]
        public float moveDampTime = 0.08f;
        [Tooltip("Stay in the grounded animation this long after leaving the ground (stairs, small bumps).")]
        public float airborneDelay = 0.12f;
        [Tooltip("Animations play faster than normal to match movement, up to this multiplier.")]
        public float maxAnimSpeed = 2.5f;

        static readonly int MoveX = Animator.StringToHash("MoveX");
        static readonly int MoveZ = Animator.StringToHash("MoveZ");
        static readonly int AnimSpeed = Animator.StringToHash("AnimSpeed");
        static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
        static readonly int IsCrouching = Animator.StringToHash("IsCrouching");
        static readonly int IsSliding = Animator.StringToHash("IsSliding");
        static readonly int TraversalParam = Animator.StringToHash("Traversal");
        static readonly int TraversalSpeed = Animator.StringToHash("TraversalSpeed");

        float _airTime, _cadence = 1f;
        float _facingYaw, _turnVelocity;
        bool _facingInit;
        bool _bodyHidden;
        Renderer[] _renderers;
        RifleHoldPose _riflePose;
        bool _triedRiflePose;
        readonly SecondaryHoldPose _secondaryPose = new SecondaryHoldPose();

        void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!input) input = GetComponent<PlayerInputReader>();
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!model && animator) model = animator.transform;
            if (!cameraRig) cameraRig = FindAnyObjectByType<PlayerCameraRig>();
            if (animator) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _actions = animator ? animator.GetLayerIndex("Actions") : -1;
            _equipment = animator ? animator.GetLayerIndex("Equipment") : -1;
            _renderers = model ? model.GetComponentsInChildren<Renderer>() : new Renderer[0];
        }

        void Start()
        {
            if (!input || !input.useThirdPerson || !animator || !cameraRig || !motor) return;
            if (!ZeroPoint.ThirdPerson.PlayerSetup.Activate(this)) input.useThirdPerson = false;
        }

        void OnEnable()
        {
            if (motor) { motor.Jumped += OnJumped; motor.Landed += OnLanded; }
        }

        void OnDisable()
        {
            if (motor) { motor.Jumped -= OnJumped; motor.Landed -= OnLanded; }
            _riflePose?.SetVisible(false);
            _secondaryPose.Hide();
        }

        void OnJumped()
        {
            _airTime = airborneDelay;
            _jumping = true;
            _land = false;
        }

        int _actions, _equipment;
        string _action;
        float _actionWeight, _actionClock, _actionLength, _equipClock;
        float _turnStart, _turnAngle;
        bool _previousLow, _previousSlide, _previousDodge, _jumping, _land, _started;
        EquipmentSlot _lastSlot;
        bool _holster;
        public bool Turning => _turnAngle != 0f;

        void OnLanded(float speed)
        {
            _land = _started && !motor.IsTraversing && (_jumping || speed > 3f);
            _jumping = false;
        }

        void AnimateActions(int bodySet, float speed, float dt)
        {
            if (motor.IsTraversing) animator.SetFloat("PathTime", motor.TraversalProgress);
            if (_actions < 0 || _equipment < 0) return;
            bool low = motor.IsCrouching;
            bool blocked = motor.IsTraversing || motor.IsSliding || motor.IsDodging;
            bool third = bodySet != 0;
            string next = null;
            float phase = 0f;
            _actionClock += dt;
            if (_started && input.SelectedSlot != _lastSlot && third && !blocked)
            {
                _holster = input.SelectedSlot == EquipmentSlot.Melee;
                var slot = _holster ? _lastSlot : input.SelectedSlot;
                bool pistol = slot == EquipmentSlot.Secondary && input.Secondary == SecondaryType.Pistol;
                animator.Play(pistol ? "Equipment.Pistol" : "Equipment.Rifle", _equipment, 0);
                _equipClock = 0.48f;
            }
            _lastSlot = input.SelectedSlot;
            _equipClock = blocked || !third || motor.IsTacticalSprinting ? 0f : Mathf.Max(0f, _equipClock - dt);
            float equip = 1f - _equipClock / 0.48f;
            animator.SetFloat("EquipTime", _holster ? 1f - equip : equip);
            animator.SetLayerWeight(_equipment, Mathf.Clamp01(Mathf.Min(equip, 1f - equip) * 6f));

            if (blocked || !third || !motor.IsGrounded) _actionLength = 0f;
            if (motor.IsTraversing) _jumping = false;
            if (motor.IsDodging)
            {
                var axis = motor.DodgeAxis;
                string dir = axis.x < 0 ? "L" : axis.x > 0 ? "R" : axis.y < 0 ? "B" : "F";
                next = (motor.IsDiving ? "Dive" : "Roll") + dir;
                phase = motor.DodgeProgress;
            }
            else if (third && !blocked)
            {
                if (!motor.IsGrounded && _jumping)
                {
                    float v = motor.Velocity.y;
                    float apex = motor.settings.jumpSpeed * 0.5f;
                    if (v > apex)
                    {
                        next = "Jump_Start";
                        phase = Mathf.InverseLerp(motor.settings.jumpSpeed, apex, v);
                    }
                    else if (v > -apex)
                    {
                        next = "Jump_Apex";
                        phase = Mathf.InverseLerp(apex, -apex, v);
                    }
                }
                else if (motor.IsGrounded)
                {
                    if (_land) StartPose("Jump_Fall_Land", speed > 1f ? 0.12f : 0.19f);
                    else if (_started && low != _previousLow && !_previousSlide && !_previousDodge)
                        StartPose(low ? "Crouch_Entry" : "Crouch_Exit", speed > 1f ? 0.14f : 0.24f);
                    if (motor.IsTacticalSprinting) next = "Tactical";
                    else if (_actionClock < _actionLength)
                    {
                        next = _pose;
                        phase = _actionClock / _actionLength;
                        // Landed fires at ground contact. Skip the airborne lead-in.
                        if (next == "Jump_Fall_Land")
                            phase = Mathf.Lerp(bodySet == 3 ? 0.45f : 0.55f, 1f, phase);
                    }
                }
            }

            if (next != null && _action != next)
            {
                // Both jump clips meet at the same pose. A shared time parameter
                // would rewind the outgoing clip during a crossfade.
                if (_action != "Jump_Start" || next != "Jump_Apex") _actionWeight = 0f;
                animator.Play("Actions." + next, _actions, 0f);
            }
            if (next != null) animator.SetFloat("ActionTime", phase);
            _actionWeight = Mathf.MoveTowards(_actionWeight, next == null ? 0f : 1f, dt * 18f);
            animator.SetLayerWeight(_actions, motor.IsTraversing || (!third && !motor.IsDodging) ? 0f : _actionWeight);
            _action = next;
            _previousLow = low;
            _previousSlide = motor.IsSliding;
            _previousDodge = motor.IsDodging;
            _started = true;
            _land = false;
        }

        string _pose;
        void StartPose(string name, float seconds)
        {
            _pose = name;
            _actionClock = 0f;
            _actionLength = seconds;
        }



        void Update()
        {
            if (!motor || !animator || !input) return;
            float dt = Time.deltaTime;

            // Ground state with a short grace period so stairs don't flicker into the fall pose.
            _airTime = motor.IsGrounded ? 0f : _airTime + dt;
            bool grounded = _airTime < airborneDelay;
            Vector3 flatVelocity = motor.ResolvedVelocity;
            flatVelocity.y = 0f;
            UpdateFacing(dt, flatVelocity, 0.5f);

            // Place the body first, so this frame's animation and foot IK start from the right spot.
            if (model)
                model.SetPositionAndRotation(motor.InterpolatedPosition, Quaternion.Euler(0f, _facingYaw, 0f));

            Quaternion toBody = Quaternion.Euler(0f, -_facingYaw, 0f);
            // Blend at the clip's native speed, then scale cadence for faster travel.
            Vector3 local = toBody * flatVelocity;
            Vector2 move = new Vector2(local.x, local.z);
            int bodySet = BodyMotionSet();
            animator.SetFloat(BodySet, bodySet);
            AnimateActions(bodySet, flatVelocity.magnitude, dt);
            float speed = move.magnitude;
            float animSpeed = 1f;
            if (bodySet != 0 && motor.IsCrouching)
            {
                move = Vector2.ClampMagnitude(move, CrouchBlendSpeed);
                animSpeed = Mathf.Clamp(speed / CrouchBlendSpeed, 1f, maxAnimSpeed);
            }
            else if (bodySet != 0 && speed > 0.01f)
            {
                // W selects the walk even at full stick. Both sprint modes use
                // the character's jog, with cadence driven by resolved ground travel.
                float radius = motor.IsSprinting ? JogBlendSpeed : 3f;
                float nativeSpeed = motor.IsSprinting ? 6f : 3f;
                move = Vector2.ClampMagnitude(move, radius);
                animSpeed = Mathf.Clamp(speed / nativeSpeed, 1f, maxAnimSpeed);
            }
            else if (speed > 0.01f)
            {
                Vector2 dir = move / speed;
                float top = TopSpeed(dir, motor.IsCrouching, motor.IsSprinting);
                if (speed > top)
                {
                    animSpeed = Mathf.Min(speed / top, maxAnimSpeed);
                    move = dir * top;
                }
            }

            animator.SetFloat(MoveX, move.x, moveDampTime, dt);
            animator.SetFloat(MoveZ, move.y, moveDampTime, dt);
            // Ease playback with the blend tree instead of stepping instantly between gaits.
            float response = moveDampTime > 0f ? 1f - Mathf.Exp(-dt / moveDampTime) : 1f;
            _cadence = Mathf.Lerp(_cadence, motor.IsTraversing ? 1f : animSpeed, response);
            animator.SetFloat(AnimSpeed, _cadence);
            animator.SetBool(IsGrounded, grounded);
            animator.SetBool(IsCrouching, motor.IsCrouching);
            animator.SetBool(IsSliding, motor.IsSliding);

            // Vault / mantle: play the clip so it finishes exactly when the move does.
            var traversal = motor.Traversal;
            // Traversal: 0 none, 1 vault, 2 mantle, 3 ledge hang, 4 climb up from a hang.
            bool climb = motor.ClimbingFromHang;
            animator.SetInteger(TraversalParam, climb ? 4 : (int)traversal);
            float clipLength = climb ? ledgeClimbClipLength
                : traversal == TraversalType.Vault ? vaultClipLength : traversal == TraversalType.Mantle ? mantleClipLength : 0f;
            animator.SetFloat(TraversalSpeed, clipLength > 0f && motor.TraversalDuration > 0f ? clipLength / motor.TraversalDuration : 1f);
        }

        void UpdateFacing(float dt, Vector3 moveDir, float minSpeed)
        {
            if (!_facingInit)
            {
                _facingYaw = input.Yaw;
                _facingInit = true;
            }

            bool firstPerson = cameraRig && cameraRig.viewMode == PlayerCameraRig.ViewMode.FirstPerson;
            if (motor.IsDodging)
            {
                _turnAngle = _turnVelocity = 0f;
                _facingYaw = motor.DodgeYaw;
                return;
            }
            bool idle = !firstPerson && motor.IsGrounded && !motor.IsSliding && !motor.IsTraversing &&
                !input.AimHeld && moveDir.sqrMagnitude < minSpeed * minSpeed;
            if (idle && !(_started && motor.IsCrouching != _previousLow) && !_land)
            {
                float delta = Mathf.DeltaAngle(_facingYaw, input.Yaw);
                if (!Turning && Mathf.Abs(delta) >= 65f && _actionClock >= _actionLength)
                {
                    _turnStart = _facingYaw;
                    _turnAngle = Mathf.Sign(delta) * 90f;
                    StartPose((motor.IsCrouching ? "Crouch_" : "") +
                        (delta > 0 ? "TurnRight_90" : "TurnLeft_90"), 0.4f);
                }
                if (Turning)
                {
                    float t = Mathf.Clamp01((_actionClock + dt) / 0.4f);
                    _facingYaw = _turnStart + _turnAngle * Mathf.SmoothStep(0f, 1f, t);
                    if (t >= 1f) _turnAngle = 0f;
                }
                _turnVelocity = 0f;
                return;
            }
            if (Turning) { _turnAngle = 0f; _actionLength = 0f; }
            float target = _facingYaw;
            if (motor.IsTraversing)
                target = Mathf.Atan2(motor.TraversalDirection.x, motor.TraversalDirection.z) * Mathf.Rad2Deg; // face the obstacle
            else if (firstPerson || input.AimHeld || thirdPersonFacing == FacingMode.FaceCamera ||
                     (input.SelectedSlot == EquipmentSlot.Primary && !motor.IsSprinting))
                target = input.Yaw;
            else if (moveDir.sqrMagnitude > minSpeed * minSpeed)
                target = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg; // keep facing the last way we moved when stopped

            if (firstPerson)
            {
                _facingYaw = target;
                _turnVelocity = 0f;
            }
            else
            {
                _facingYaw = Mathf.SmoothDampAngle(_facingYaw, target, ref _turnVelocity, turnSmoothTime, maxTurnSpeed, dt);
            }
        }

        float TopSpeed(Vector2 dir, bool crouching, bool allowSprint)
        {
            if (crouching) return Mathf.Max(0.1f, crouchTop);
            if (allowSprint) return motor.IsTacticalSprinting ? TacticalBlendSpeed : standForwardTop;
            float fwd = dir.y >= 0f ? standRunTop : standBackTop;
            // Ellipse between the forward/back and sideways top speeds.
            float a = dir.x / Mathf.Max(0.1f, standSideTop);
            float b = dir.y / Mathf.Max(0.1f, fwd);
            return 1f / Mathf.Sqrt(a * a + b * b);
        }

        void LateUpdate()
        {
            // In first person, hide the body from our own camera but keep its shadow.
            bool hide = cameraRig && cameraRig.viewMode == PlayerCameraRig.ViewMode.FirstPerson;
            if (hide != _bodyHidden)
            {
                _bodyHidden = hide;
                foreach (var r in _renderers)
                    if (r) r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }

            // Leave the animated arms free for vaults, mantles and ledge grabs.
            bool equipped = !hide && model && input && motor && !motor.IsTraversing && !motor.IsDodging;
            bool showRifle = equipped && input.SelectedSlot == EquipmentSlot.Primary;
            bool showSecondary = equipped && input.SelectedSlot == EquipmentSlot.Secondary;
            if (showSecondary) _secondaryPose.Show(model, input.Secondary, viewmodel: false);
            else _secondaryPose.Hide();
            if (showRifle && !_triedRiflePose)
            {
                _triedRiflePose = true;
                _riflePose = RifleHoldPose.CreateWorldModel(model);
            }
            _riflePose?.SetVisible(showRifle);
            if (showRifle && cameraRig && _equipClock <= 0f && !motor.IsTacticalSprinting)
                _riflePose?.Apply(input, cameraRig);
        }
    }
}
