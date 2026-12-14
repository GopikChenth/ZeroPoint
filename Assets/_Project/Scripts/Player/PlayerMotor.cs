using System;
using UnityEngine;

namespace ZeroPoint.Player
{
    public enum MoveState { Grounded, Airborne, Sliding, Traversing }

    /// <summary>
    /// Fixed-tick movement with direct control or momentum-based strafing, selected by profile.
    ///
    /// The simulation only reads a PlayerInputState per tick, so the same code can later run on a
    /// server and be replayed on the client for prediction.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public partial class PlayerMotor : MonoBehaviour
    {
        [Tooltip("Optional preset copied into Settings at startup. Leave empty to use inline settings.")]
        public MovementProfile profile;
        public PlayerMovementSettings settings = new PlayerMovementSettings();
        [Tooltip("What counts as ground/ceiling for checks. The player's own layer is removed automatically.")]
        public LayerMask collisionMask = Physics.DefaultRaycastLayers;

        /// <summary>Fired when touching down. Argument = downward speed at impact (m/s).</summary>
        public event Action<float> Landed;
        public event Action Jumped;
        public event Action SlideCancelled;
        public event Action TacticalSprintStarted;

        public Vector3 Velocity => _velocity;
        /// <summary>Actual capsule travel per second on the last tick, for presentation only.</summary>
        public Vector3 ResolvedVelocity { get; private set; }
        public float HorizontalSpeed => new Vector2(_velocity.x, _velocity.z).magnitude;
        public bool IsGrounded => _grounded;
        public bool IsCrouching => _crouching;
        public bool IsSliding => _sliding;
        public bool IsDodging => _dodgeTime > 0f;
        public bool IsDiving { get; private set; }
        public Vector2 DodgeAxis { get; private set; }
        public float DodgeYaw { get; private set; }
        public float DodgeProgress => 1f - Mathf.Clamp01(_dodgeTime / DodgeDuration);
        float DodgeDuration => IsDiving ? 0.88f : 0.64f;
        float _dodgeTime, _dodgeCooldown;
        Vector3 _dodgeDirection;
        public bool IsSprinting => _sprinting;
        public bool IsTacticalSprinting => _tacSprinting;
        /// <summary>0..1, tactical sprint needs a full charge to start.</summary>
        public float TacticalSprintCharge => _tacSprinting ? 1f - _tacTime / Mathf.Max(0.01f, settings.tacticalSprintDuration) : _tacCharge;
        public MoveState State => IsTraversing ? MoveState.Traversing : _sliding ? MoveState.Sliding : _grounded ? MoveState.Grounded : MoveState.Airborne;
        public float TickDelta => 1f / Mathf.Max(1, settings.tickRate);

        /// <summary>Smoothed between ticks so the camera is perfectly smooth at any frame rate.</summary>
        public Vector3 InterpolatedPosition => Vector3.Lerp(_prevPos, _currPos, _alpha);
        public float InterpolatedEyeHeight => Mathf.Lerp(_prevEye, _currEye, _alpha);
        public Vector3 InterpolatedEyePosition => InterpolatedPosition + Vector3.up * InterpolatedEyeHeight;

        CharacterController _cc;
        PlayerInputReader _input;

        Vector3 _velocity;
        Vector3 _groundNormal = Vector3.up;
        bool _grounded, _crouching, _sliding, _sprinting;
        float _jumpBuffer, _coyote, _slideCooldown, _fallSpeed, _slideTime;
        bool _tacSprinting, _crouchBlocked;
        float _tacCharge = 1f, _tacTime, _lastSprintPressTime = -10f, _simTime;
        float _eyeHeight;

        float _accumulator, _alpha;
        Vector3 _prevPos, _currPos;
        float _prevEye, _currEye;

        Vector3 _spawnPos;
        float _spawnYaw;

        // Root motion handed over by the Animator (see CharacterRootMotion).
        bool _rootMotionActive;
        Vector3 _rootMotionAccum;
        float _rootMotionTime;

        /// <summary>True while ground movement is coming from the animation instead of input physics.</summary>
        public bool RootMotionDriving => _rootMotionActive && _grounded && !_sliding;

        /// <summary>Called every animation frame with the animation's world-space root displacement.</summary>
        public void PushRootMotion(Vector3 worldDelta, float deltaTime, bool active)
        {
            _rootMotionActive = active;
            if (active)
            {
                _rootMotionAccum += worldDelta;
                _rootMotionTime += deltaTime;
            }
            else
            {
                _rootMotionAccum = Vector3.zero;
                _rootMotionTime = 0f;
            }
        }

        void Awake()
        {
            if (profile) settings = profile.settings.Copy();
            _cc = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();

            // The player must not detect itself in overlap checks.
            if (gameObject.layer == 0)
                gameObject.layer = 2; // "Ignore Raycast"
            collisionMask &= ~(1 << gameObject.layer);

            _cc.radius = settings.radius;
            ApplyCapsuleHeight(settings.standHeight);
            _cc.stepOffset = settings.stepOffset;
            _cc.slopeLimit = settings.slopeLimit;
            _cc.skinWidth = 0.02f;
            _cc.minMoveDistance = 0f;

            _eyeHeight = settings.standEyeHeight;
            _spawnPos = transform.position;
            _spawnYaw = transform.eulerAngles.y;
            SnapInterpolation();
        }

        void Update()
        {
            // R, or falling off the map, puts the player back at the spawn point.
            bool fellOff = settings.fallRespawnDepth > 0f && transform.position.y < _spawnPos.y - settings.fallRespawnDepth;
            if (_input.ResetPressedThisFrame || fellOff)
                Teleport(_spawnPos, _spawnYaw);

            float dt = TickDelta;
            _accumulator = Mathf.Min(_accumulator + Time.deltaTime, 0.25f);
            while (_accumulator >= dt)
            {
                _prevPos = _currPos;
                _prevEye = _currEye;

                Tick(_input.ConsumeTickInput(), dt);

                _currPos = transform.position;
                ResolvedVelocity = (_currPos - _prevPos) / dt;
                _currEye = _eyeHeight;
                _accumulator -= dt;
            }
            _alpha = _accumulator / dt;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _cc.enabled = true;
            _input.SetLook(yaw, 0f);
            ResetMovementState();
        }

        void ResetMovementState()
        {
            _input.ClearPendingPresses();
            _velocity = Vector3.zero;
            _groundNormal = Vector3.up;
            _grounded = _sprinting = _sliding = _crouchBlocked = _tacSprinting = false;
            _jumpBuffer = _coyote = _slideCooldown = _slideTime = _fallSpeed = 0f;
            _dodgeTime = _dodgeCooldown = 0f;
            IsDiving = false;
            _simTime = _tacTime = _accumulator = _alpha = 0f;
            _lastSprintPressTime = float.NegativeInfinity;
            _tacCharge = 1f;
            PushRootMotion(Vector3.zero, 0f, false);
            ResetTraversal();

            // A custom teleport destination may only have crouching clearance.
            _crouching = !CapsuleFits(transform.position, settings.standHeight) &&
                          CapsuleFits(transform.position, settings.crouchHeight);
            ApplyCapsuleHeight(_crouching ? settings.crouchHeight : settings.standHeight);
            _cc.stepOffset = settings.stepOffset;
            _eyeHeight = _crouching ? settings.crouchEyeHeight : settings.standEyeHeight;
            SnapInterpolation();
        }

        void SnapInterpolation()
        {
            ResolvedVelocity = Vector3.zero;
            _prevPos = _currPos = transform.position;
            _prevEye = _currEye = _eyeHeight;
        }

        // ------------------------------------------------------------------ tick

        void Tick(PlayerInputState input, float dt)
        {
            var s = settings;

            Quaternion yawRot = Quaternion.Euler(0f, input.Yaw, 0f);
            transform.rotation = yawRot;

            Vector3 wishDir = yawRot * new Vector3(input.Move.x, 0f, input.Move.y);
            float wishMag = wishDir.magnitude;
            float wishAmount = Mathf.Clamp01(wishMag);
            wishDir = wishMag > 0.0001f ? wishDir / wishMag : Vector3.zero;

            _simTime += dt;
            _jumpBuffer = input.JumpPressed ? s.jumpBufferTime : _jumpBuffer - dt;
            _slideCooldown -= dt;
            _dodgeCooldown -= dt;
            _travCooldown -= dt;

            // Mantles, vaults and ledge hangs move along their own path and ignore normal movement.
            if (IsTraversing)
            {
                TickTraversal(input, dt);
                UpdateEye(dt);
                return;
            }

            UpdateGround();
            if (!_grounded) _dodgeTime = 0f;
            if (input.DodgePressed && _grounded && !_sliding && !_crouching &&
                _dodgeCooldown <= 0f && !input.JumpPressed && !input.CrouchPressed)
            {
                Vector2 axis = input.Move;
                DodgeAxis = axis.sqrMagnitude < 0.01f ? Vector2.up :
                    Mathf.Abs(axis.x) > Mathf.Abs(axis.y) ? Vector2.right * Mathf.Sign(axis.x)
                    : Vector2.up * Mathf.Sign(axis.y);
                DodgeYaw = input.Yaw;
                _dodgeDirection = yawRot * new Vector3(DodgeAxis.x, 0f, DodgeAxis.y);
                IsDiving = input.SprintHeld;
                _dodgeTime = DodgeDuration;
                _dodgeCooldown = DodgeDuration + 0.35f;
                StopSprinting();
                Crouch();
            }
            if (IsDodging)
            {
                _jumpBuffer = 0f;
                _coyote = 0f;
                // Integrate a smooth speed envelope over this tick, including the last fraction.
                float t0 = DodgeProgress;
                _dodgeTime = Mathf.Max(0f, _dodgeTime - dt);
                float t1 = DodgeProgress;
                float travel = (IsDiving ? 4f : 2.6f) * (Mathf.SmoothStep(0, 1, t1) - Mathf.SmoothStep(0, 1, t0));
                _velocity = _dodgeDirection * (travel / dt);
                Move(dt);
                if (!IsDodging)
                {
                    _velocity = Vector3.zero;
                    if (!input.CrouchHeld) TryStand();
                }
                UpdateEye(dt);
                return;
            }
            bool canJump = _grounded;
            _coyote = canJump ? s.coyoteTime : _coyote - dt;

            // Uses last tick's crouch state, so pressing crouch while sprinting can start a slide.
            bool aiming = input.AimHeld && s.aimSpeed > 0f;
            _sprinting = _grounded && !_crouching && !aiming && input.SprintHeld && input.Move.y > 0.1f;

            UpdateTacticalSprint(input, dt);
            UpdateCrouchAndSlide(input, dt);
            if (_crouching) StopSprinting();

            // Jump near a ledge = vault / mantle / ledge hang instead of a jump.
            if (TryStartTraversal(input, wishDir, wishAmount))
            {
                TickTraversal(input, dt);
                UpdateEye(dt);
                return;
            }

            bool wantsJump = _jumpBuffer > 0f || (s.autoBhop && input.JumpHeld);
            if (wantsJump && (canJump || _coyote > 0f))
            {
                // Jumping on the landing tick skips ground friction entirely: this is bunny hopping.
                Jump();
                AirMove(wishDir, wishAmount, dt);
            }
            else if (_grounded)
            {
                if (RootMotionDriving) RootMotionMove();
                else GroundMove(wishDir, wishAmount, input.Move, aiming, dt);
            }
            else
            {
                AirMove(wishDir, wishAmount, dt);
            }

            ClampSpeed();
            Move(dt);
            UpdateEye(dt);
        }

        void UpdateEye(float dt)
        {
            var s = settings;
            _eyeHeight = Mathf.MoveTowards(_eyeHeight,
                _crouching ? s.crouchEyeHeight : s.standEyeHeight,
                s.eyeHeightSpeed * dt);
        }

        // ------------------------------------------------------------------ ground

        void UpdateGround()
        {
            bool wasGrounded = _grounded;
            _grounded = false;
            _groundNormal = Vector3.up;

            if (_velocity.y <= 0.01f)
            {
                float r = _cc.radius * 0.9f;
                Vector3 origin = transform.position + Vector3.up * (_cc.radius + 0.05f);
                float dist = 0.05f + (_cc.radius - r) + _cc.skinWidth + settings.groundCheckDistance;

                if (Physics.SphereCast(origin, r, Vector3.down, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    Vector3 normal = hit.normal;
                    // Sphere casts report rounded normals on edges; confirm with a straight ray.
                    if (!IsWalkable(normal) &&
                        Physics.Raycast(origin, Vector3.down, out RaycastHit ray, dist + r + 0.1f, collisionMask, QueryTriggerInteraction.Ignore))
                        normal = ray.normal;

                    if (IsWalkable(normal))
                    {
                        _grounded = true;
                        _groundNormal = normal;
                    }
                }
            }

            // The lower sphere can already overlap a steep ramp at the cast origin.
            // Only accept support under the capsule, never a wall beside it.
            if (!_grounded && settings.directMovement && _velocity.y <= 0.01f)
            {
                float radius = _cc.radius;
                float reach = settings.groundCheckDistance + _cc.skinWidth;
                float minSupportY = Mathf.Cos(settings.slopeLimit * Mathf.Deg2Rad);
                Vector3 center = transform.position + Vector3.up * radius;
                if (Physics.Raycast(center, Vector3.down, out var support, radius / minSupportY + reach,
                    collisionMask, QueryTriggerInteraction.Ignore) &&
                    IsWalkable(support.normal) &&
                    support.distance <= radius / support.normal.y + reach)
                {
                    _grounded = true;
                    _groundNormal = support.normal;
                }
            }

            if (_grounded) _takeoffHeight = null;
            if (_grounded && !wasGrounded)
            {
                _velocity.y = 0f;
                // A jump landing on an incline loses its uphill carry. Held input
                // can accelerate again on walkable ground in this same tick.
                if (settings.directMovement) _velocity = RemoveUphill(_velocity, _groundNormal);
                Landed?.Invoke(_fallSpeed);
                _fallSpeed = 0f;
            }
        }

        void RootMotionMove()
        {
            // Turn the animation's displacement into a velocity, so jumps and transitions keep the momentum.
            _velocity.y = 0f;
            if (_rootMotionTime > 0.0001f)
            {
                Vector3 v = _rootMotionAccum / _rootMotionTime;
                _velocity.x = v.x;
                _velocity.z = v.z;
            }
            _rootMotionAccum = Vector3.zero;
            _rootMotionTime = 0f;
        }

        bool IsWalkable(Vector3 normal) => Vector3.Angle(normal, Vector3.up) <= settings.slopeLimit;

        static Vector3 RemoveUphill(Vector3 motion, Vector3 normal)
        {
            Vector3 downhill = new Vector3(normal.x, 0f, normal.z);
            if (downhill.sqrMagnitude < 0.0001f) return motion;
            downhill.Normalize();
            return motion - downhill * Mathf.Min(0f, Vector3.Dot(motion, downhill));
        }

        void GroundMove(Vector3 wishDir, float wishAmount, Vector2 localMove, bool aiming, float dt)
        {
            var s = settings;
            _velocity.y = 0f;

            if (_sliding)
            {
                ApplyFriction(s.slideFriction, dt);
                if (s.directMovement && wishAmount > 0f && Vector3.Dot(_velocity, wishDir) > 0f)
                    _velocity = Vector3.RotateTowards(_velocity, wishDir, dt * wishAmount, 0f);
                // HighMobility retains downhill acceleration.
                Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, _groundNormal);
                downhill.y = 0f;
                _velocity += downhill * (s.slideSlopeGravity * dt);
            }
            else
            {
                float maxSpeed = _crouching ? s.crouchSpeed
                    : _sprinting && _tacSprinting ? s.tacticalSprintSpeed
                    : _sprinting ? s.sprintSpeed
                    : s.walkSpeed;
                maxSpeed *= s.DirectionMultiplier(localMove);
                if (aiming) maxSpeed = Mathf.Min(maxSpeed, s.aimSpeed);
                if (s.directMovement)
                {
                    Vector3 target = wishDir * (maxSpeed * wishAmount);
                    bool braking = Vector3.Dot(_velocity, target - _velocity) < 0f;
                    _velocity = Vector3.MoveTowards(_velocity, target,
                        (braking ? s.moveBraking : s.moveAcceleration) * dt);
                }
                else
                {
                    ApplyFriction(wishAmount > 0.0001f ? s.groundFriction : s.releaseFriction, dt);
                    Accelerate(wishDir, maxSpeed * wishAmount, s.groundAccel, dt);
                }
            }
        }

        void ApplyFriction(float friction, float dt)
        {
            float speed = HorizontalSpeed;
            if (speed < 0.01f)
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                return;
            }
            float control = Mathf.Max(speed, settings.stopSpeed);
            float newSpeed = Mathf.Max(speed - control * friction * dt, 0f);
            float scale = newSpeed / speed;
            _velocity.x *= scale;
            _velocity.z *= scale;
        }

        void Accelerate(Vector3 wishDir, float wishSpeed, float accel, float dt)
        {
            if (wishSpeed <= 0f) return;
            float current = _velocity.x * wishDir.x + _velocity.z * wishDir.z;
            float add = wishSpeed - current;
            if (add <= 0f) return;
            float accelSpeed = Mathf.Min(accel * wishSpeed * dt, add);
            _velocity.x += wishDir.x * accelSpeed;
            _velocity.z += wishDir.z * accelSpeed;
        }

        // ------------------------------------------------------------------ air

        void AirMove(Vector3 wishDir, float wishAmount, float dt)
        {
            var s = settings;
            float wishSpeed = s.walkSpeed * wishAmount;
            if (s.directMovement && wishSpeed > 0f)
            {
                Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z);
                Vector3 target = wishDir * Mathf.Max(wishSpeed, flat.magnitude);
                flat = Vector3.MoveTowards(flat, target, s.airSteering * wishAmount * dt);
                _velocity.x = flat.x;
                _velocity.z = flat.z;
            }
            else if (wishSpeed > 0f)
            {
                // The low cap on how much speed you can add *in your wish direction* is what makes
                // air strafing work: turning smoothly while strafing keeps adding speed sideways.
                float capped = Mathf.Min(wishSpeed, s.airSpeedCap);
                float current = _velocity.x * wishDir.x + _velocity.z * wishDir.z;
                float add = capped - current;
                if (add > 0f)
                {
                    float accelSpeed = Mathf.Min(s.airAccel * wishSpeed * dt, add);
                    _velocity.x += wishDir.x * accelSpeed;
                    _velocity.z += wishDir.z * accelSpeed;
                }
            }
            _velocity.y = Mathf.Max(_velocity.y - s.gravity * dt, -s.maxFallSpeed);
        }

        void Jump()
        {
            StopSprinting();
            _takeoffHeight = transform.position.y;
            _velocity.y = settings.jumpSpeed;
            _grounded = false;
            _coyote = 0f;
            _jumpBuffer = 0f;
            _sliding = false; // slide-jump keeps the slide's momentum
            Jumped?.Invoke();
        }

        void ClampSpeed()
        {
            float max = settings.maxHorizontalSpeed;
            if (max <= 0f) return;
            float speed = HorizontalSpeed;
            if (speed > max)
            {
                float scale = max / speed;
                _velocity.x *= scale;
                _velocity.z *= scale;
            }
        }

        // ------------------------------------------------------------------ crouch & slide

        void UpdateCrouchAndSlide(PlayerInputState input, float dt)
        {
            var s = settings;
            if (input.CrouchPressed) _crouchBlocked = false;

            if (_sliding)
            {
                _slideTime += dt;
                if (WantsSlideCancel(input))
                {
                    CancelSlide();
                    return;
                }
                if (SlideShouldEnd(input))
                {
                    _sliding = false;
                    if (!input.CrouchHeld) TryStand();
                }
                return;
            }

            if (WantsSlideStart(input))
            {
                StartSlide();
                Crouch();
                return;
            }

            // After a slide cancel in Hold mode, crouch stays ignored until the button is let go.
            if (_crouchBlocked)
            {
                if (input.CrouchHeld) return;
                _crouchBlocked = false;
            }

            if (input.CrouchHeld && !_crouching) Crouch();
            else if (!input.CrouchHeld && _crouching) TryStand();
        }

        // Slide input rules live in these three checks, so new input modes (or a settings-menu
        // option) only have to change them, not the slide physics.

        bool WantsSlideStart(PlayerInputState input)
        {
            var s = settings;
            // Both modes start on the press; Hold mode then keeps going while the button stays down.
            return input.CrouchPressed && !_crouching && _grounded && _sprinting &&
                   _slideCooldown <= 0f && HorizontalSpeed >= s.slideMinStartSpeed;
        }

        bool WantsSlideCancel(PlayerInputState input)
        {
            var s = settings;
            if (_slideTime < s.slideCancelMinTime) return false;
            if (s.slideCancelWithSprint && input.SprintPressed) return true;
            switch (s.slideInputMode)
            {
                case SlideInputMode.Tap:
                    return s.slideCancelWithCrouch && input.CrouchPressed;
                case SlideInputMode.Hold:
                    return s.slideReleaseCancels && !input.CrouchHeld;
            }
            return false;
        }

        bool SlideShouldEnd(PlayerInputState input)
        {
            var s = settings;
            if (!_grounded || HorizontalSpeed < s.slideEndSpeed) return true;
            if (s.slideMaxDuration > 0f && _slideTime >= s.slideMaxDuration) return true;
            return s.slideInputMode == SlideInputMode.Hold && !input.CrouchHeld && _slideTime >= s.slideCancelMinTime;
        }

        /// <summary>Slide cancel: pop straight back up, keep the momentum, sprint again.</summary>
        void CancelSlide()
        {
            var s = settings;
            _sliding = false;
            _slideCooldown = s.slideCancelCooldown;
            TryStand();
            _crouchBlocked = true; // don't drop straight back into a crouch if the button is still held
            if (s.slideCancelRefreshesTacticalSprint) _tacCharge = 1f;
            SlideCancelled?.Invoke();
        }

        // ------------------------------------------------------------------ tactical sprint

        void UpdateTacticalSprint(PlayerInputState input, float dt)
        {
            var s = settings;
            if (!_grounded)
            {
                StopSprinting();
                return; // Preserve remaining charge until grounded.
            }
            if (input.SprintPressed && _sprinting)
            {
                bool doubleTap = _simTime - _lastSprintPressTime <= s.doubleTapWindow;
                _lastSprintPressTime = _simTime;
                if (doubleTap && !_tacSprinting && s.tacticalSprintEnabled && _tacCharge >= 0.999f &&
                    _grounded && !_crouching && input.Move.y > 0.5f)
                {
                    _tacSprinting = true;
                    _tacTime = 0f;
                    TacticalSprintStarted?.Invoke();
                }
            }

            if (_tacSprinting)
            {
                _tacTime += dt;
                if (_tacTime >= s.tacticalSprintDuration || !_sprinting || input.Move.y < 0.5f)
                    StopTacticalSprint();
            }
            else if (_tacCharge < 1f)
            {
                _tacCharge = Mathf.Min(1f, _tacCharge + dt / Mathf.Max(0.01f, s.tacticalSprintRecharge));
            }
        }

        void StopSprinting()
        {
            _sprinting = false;
            StopTacticalSprint();
        }

        void StopTacticalSprint()
        {
            if (!_tacSprinting) return;
            _tacSprinting = false;
            // Whatever was left over is kept; it refills from there.
            _tacCharge = Mathf.Clamp01(1f - _tacTime / Mathf.Max(0.01f, settings.tacticalSprintDuration));
        }

        void StartSlide()
        {
            var s = settings;
            float speed = HorizontalSpeed;
            float newSpeed = Mathf.Max(speed, Mathf.Min(speed + s.slideBoost, s.slideBoostCap));
            float scale = newSpeed / Mathf.Max(speed, 0.0001f);
            _velocity.x *= scale;
            _velocity.z *= scale;
            _sliding = true;
            _sprinting = false;
            _slideTime = 0f;
            _slideCooldown = s.slideCooldown;
            StopTacticalSprint();
        }

        void Crouch()
        {
            var s = settings;
            _crouching = true;
            ApplyCapsuleHeight(s.crouchHeight);

            if (!_grounded)
            {
                // Mid-air crouch tucks the legs up instead of dropping the head (Source-style),
                // which is what lets crouch-jumps reach higher ledges.
                float before = transform.position.y;
                _cc.Move(Vector3.up * (s.standHeight - s.crouchHeight));
                _eyeHeight -= transform.position.y - before; // camera stays put
            }
        }

        void TryStand()
        {
            var s = settings;
            float extra = s.standHeight - s.crouchHeight;
            Vector3 pos = transform.position;
            float r = _cc.radius * 0.95f;

            if (!_grounded)
            {
                // In the air, drop the legs back down if there is room below.
                Vector3 below0 = pos + Vector3.up * (r - extra);
                Vector3 below1 = pos + Vector3.up * Mathf.Max(r - extra, -r);
                if (IsFree(below0, below1, r))
                {
                    float before = pos.y;
                    _cc.Move(Vector3.down * extra);
                    float moved = before - transform.position.y;
                    if (moved >= extra - 0.01f)
                    {
                        _crouching = false;
                        ApplyCapsuleHeight(s.standHeight);
                        _eyeHeight += moved;
                        return;
                    }
                    _cc.Move(Vector3.up * moved); // didn't fit, undo
                    pos = transform.position;
                }
            }

            // Otherwise stand up in place if there is headroom.
            Vector3 a = pos + Vector3.up * (s.crouchHeight - r);
            Vector3 b = pos + Vector3.up * (s.standHeight - r);
            if (IsFree(a, b, r))
            {
                _crouching = false;
                ApplyCapsuleHeight(s.standHeight);
            }
        }

        bool IsFree(Vector3 p0, Vector3 p1, float radius) =>
            !Physics.CheckCapsule(p0, p1, radius, collisionMask, QueryTriggerInteraction.Ignore);

        void ApplyCapsuleHeight(float height)
        {
            _cc.height = height;
            _cc.center = new Vector3(0f, height * 0.5f, 0f); // feet stay at the transform position
        }

        // ------------------------------------------------------------------ collision

        void Move(float dt)
        {
            Vector3 displacement;
            if (_grounded)
            {
                // Follow the slope at full speed, and push down a little to stick to stairs/slopes.
                Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z);
                Vector3 along = settings.directMovement
                    ? flat - Vector3.up * (Vector3.Dot(flat, _groundNormal) / _groundNormal.y)
                    : Vector3.ProjectOnPlane(flat, _groundNormal);
                if (along.sqrMagnitude > 1e-6f) along = along.normalized * flat.magnitude;
                displacement = (along + Vector3.down * settings.groundStickSpeed) * dt;
                _cc.stepOffset = settings.stepOffset;
            }
            else
            {
                _fallSpeed = Mathf.Max(0f, -_velocity.y);
                displacement = _velocity * dt;
                if (settings.directMovement && HorizontalSpeed > 0.01f)
                    displacement = LimitRampImpact(displacement);
                _cc.stepOffset = 0f; // no snapping up onto ledges mid-air
            }

            CollisionFlags flags = _cc.Move(displacement);
            if ((flags & CollisionFlags.Above) != 0 && _velocity.y > 0f)
                _velocity.y = 0f;
        }

        Vector3 LimitRampImpact(Vector3 delta)
        {
            // CharacterController.Move can redirect horizontal travel up a walkable
            // ramp before OnControllerColliderHit fires. Sweep the lower sphere first.
            Vector3 center = transform.position + Vector3.up * _cc.radius;
            float distance = delta.magnitude;
            if (!Physics.SphereCast(center, _cc.radius, delta / distance, out var hit,
                    distance + _cc.skinWidth, collisionMask, QueryTriggerInteraction.Ignore) ||
                hit.normal.y <= 0f || Vector3.Dot(delta, hit.normal) >= 0f)
                return delta;

            float fraction = Mathf.Clamp01((hit.distance - _cc.skinWidth) / distance);
            _velocity = RemoveUphill(_velocity, hit.normal);
            return delta * fraction + RemoveUphill(delta, hit.normal) * (1f - fraction);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Vector3 n = hit.normal;
            bool walkable = IsWalkable(n);

            // Walkable landings stop the fall. On steep faces keep the full normal
            // so the projection below converts gravity into downhill motion.
            if (settings.directMovement && walkable) return;
            if (_grounded)
            {
                if (walkable) return;
                // Ignore the faces of steps the controller is about to climb.
                if (_grounded && hit.point.y - transform.position.y <= settings.stepOffset + 0.05f) return;
                n.y = 0f;
                if (n.sqrMagnitude < 1e-6f) return;
                n.Normalize();
            }

            // Remove the part of our velocity going into the surface (wall slide / surf / ceiling).
            float into = Vector3.Dot(_velocity, n);
            if (into < 0f) _velocity -= n * into;
        }
    }
}
