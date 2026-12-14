using UnityEngine;
using UnityEngine.InputSystem;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Player camera, first person or over-the-shoulder third person (V toggles).
    /// Lives on its own object (not parented to the player) and follows the motor's interpolated
    /// eye position, so it's smooth even though movement runs at a fixed tick.
    ///
    /// Third person: narrower FOV, tight shoulder framing, a lagged spring follow (aim stays instant),
    /// wall collision that pulls in fast and eases back out, zoom when aiming.
    /// Both views: speed FOV, strafe/slide tilt, landing and traversal dip, breathing sway, footstep bob,
    /// trauma shake (landings, vaults, slides, sprint) and a recoil spring for weapons.
    /// CameraSettings provides the defaults. PlayerAimSettings supplies local player preferences.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PlayerCameraRig : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerInputReader input;
        [Tooltip("All camera values. Select the asset to tweak them, live in Play mode.")]
        public CameraSettings settings;

        public enum ViewMode { FirstPerson, ThirdPersonShoulder }

        [Header("View (V toggles in play mode)")]
        public ViewMode viewMode = ViewMode.ThirdPersonShoulder;

        /// <summary>0 = hip, 1 = fully aimed in (smoothed).</summary>
        public float AimAmount => _aim;

        internal Vector3 CrosshairTarget(out Ray ray)
        {
            ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int mask = settings.collision.mask & ~(1 << motor.gameObject.layer);
            return Physics.Raycast(ray, out RaycastHit hit, _cam.farClipPlane, mask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : ray.GetPoint(_cam.farClipPlane);
        }

        internal float VerticalFov => _cam.fieldOfView;
        internal float StepPhase => _bobPhase;
        float _traversalHeight;
        Camera _cam;
        float _fovBoost, _roll, _dip, _dipVel, _aim, _trauma, _bobPhase, _bobAmp, _time, _seed;
        float _camDist = -1f;
        Vector3 _pivot, _pivotVel;
        Transform _head;
        float _bodyFollow;
        bool _pivotInit, _wasSliding;
        Vector2 _recoil, _recoilVel;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.nearClipPlane = 0.03f;
            if (!motor) motor = FindAnyObjectByType<PlayerMotor>();
            if (motor && !input) input = motor.GetComponent<PlayerInputReader>();
            if (!settings) settings = ScriptableObject.CreateInstance<CameraSettings>(); // defaults
            _seed = Random.value * 100f;
            var anim = motor ? motor.GetComponentInChildren<Animator>() : null;
            if (anim && anim.isHuman) _head = anim.GetBoneTransform(HumanBodyBones.Head);
        }

        void OnEnable()
        {
            if (!motor) return;
            motor.Landed += OnLanded;
            motor.TraversalStarted += OnTraversalStarted;
        }

        void OnDisable()
        {
            if (!motor) return;
            motor.Landed -= OnLanded;
            motor.TraversalStarted -= OnTraversalStarted;
        }

        // ------------------------------------------------------------------ hooks for other systems

        /// <summary>Add camera shake (trauma 0-1; it fades out on its own). For explosions, hits, etc.</summary>
        public void AddShake(float trauma) => _trauma = Mathf.Clamp01(_trauma + trauma);

        /// <summary>Kick the view (degrees: up, right). It springs back by itself. For weapon recoil.</summary>
        public void AddRecoil(float pitchUp, float yawRight)
        {
            // Velocity that makes a near-critically damped spring peak at roughly the requested angle.
            float w = Mathf.Max(0.1f, settings.recoil.returnSpeed);
            _recoilVel += new Vector2(-pitchUp, yawRight) * (w * 2.72f);
        }

        void OnLanded(float impactSpeed)
        {
            _dipVel -= Mathf.Min(impactSpeed * settings.dip.landingDipStrength, 7f);
            AddShake(impactSpeed / 10f * settings.shake.landingShake);
        }

        void OnTraversalStarted(TraversalType type, float height)
        {
            _dipVel -= settings.dip.traversalDip;
            AddShake(settings.shake.traversalShake);
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            if (!input || input.SettingsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
                viewMode = viewMode == ViewMode.FirstPerson ? ViewMode.ThirdPersonShoulder : ViewMode.FirstPerson;
        }

        void LateUpdate()
        {
            if (!motor || !input) return;
            var c = settings;
            float dt = Time.deltaTime;
            _time += dt;
            bool thirdPerson = viewMode == ViewMode.ThirdPersonShoulder;

            // Aim zoom.
            _aim = Mathf.Lerp(_aim, input.AimHeld && !motor.IsTraversing ? 1f : 0f, 1f - Mathf.Exp(-c.view.aimZoomSpeed * dt));

            var prefs = input.AimSettings;
            float motion = prefs.CameraMotion * Mathf.Lerp(1f, 0.25f, _aim);
            UpdateFeedbackSprings(c, dt);

            // Shake: one-off trauma fades; sprinting holds a low floor.
            if (motor.IsSliding && !_wasSliding) AddShake(c.shake.slideShake);
            _wasSliding = motor.IsSliding;
            _trauma = Mathf.Max(0f, _trauma - c.shake.traumaDecay * dt);
            float floor = !motor.IsGrounded ? 0f
                : motor.IsTacticalSprinting ? c.shake.tacticalSprintShake
                : motor.IsSprinting ? c.shake.sprintShake : 0f;
            float shakeAmount = Mathf.Pow(Mathf.Max(_trauma, floor), 2f) * (thirdPerson ? c.shake.thirdPersonScale : 1f) * motion;
            float nt = _time * c.shake.frequency;
            Vector3 shakeRot = new Vector3(Noise(nt, 0), Noise(nt, 1), Noise(nt, 2) * 0.5f) * (c.shake.maxAngle * shakeAmount);
            Vector3 shakePos = new Vector3(Noise(nt, 3), Noise(nt, 4), 0f) * (c.shake.maxOffset * shakeAmount);

            // Roll: lean into strafes, more while sliding.
            var ms = motor.settings;
            Vector3 right = Quaternion.Euler(0f, input.Yaw, 0f) * Vector3.right;
            float lateral = Vector3.Dot(motor.Velocity, right) / Mathf.Max(0.01f, ms.walkSpeed);
            float targetRoll = Mathf.Clamp(-lateral * c.tilt.strafeTilt, -c.tilt.strafeTilt * 1.5f, c.tilt.strafeTilt * 1.5f);
            if (!motor.IsGrounded) targetRoll *= 0.3f;
            if (motor.IsSliding) targetRoll += c.tilt.slideTilt;
            _roll = Mathf.Lerp(_roll, targetRoll, 1f - Mathf.Exp(-c.tilt.tiltSmoothing * dt));
            float roll = _roll * (thirdPerson ? c.tilt.thirdPersonTiltScale : 1f) * motion;

            // Breathing sway (fades as you move) and a footstep bob on the ground.
            float speed = motor.IsTraversing ? 0f : motor.HorizontalSpeed;
            float swayScale = (thirdPerson ? c.sway.thirdPersonScale : 1f) * motion;
            float idle = 1f - 0.7f * Mathf.Clamp01(speed / 3f);
            float swayPitch = c.sway.idleSwayAngle * idle * Mathf.Sin(_time * 2f * Mathf.PI * c.sway.idleSwayFrequency);
            float swayYaw = c.sway.idleSwayAngle * 0.6f * idle * Mathf.Sin(_time * 2f * Mathf.PI * c.sway.idleSwayFrequency * 0.71f + 1.3f);
            bool onFeet = motor.IsGrounded && !motor.IsSliding && !motor.IsTraversing && !motor.IsDodging;
            float targetBob = onFeet ? c.sway.moveBobHeight * Mathf.Clamp01(speed / 5f) : 0f;
            _bobAmp = Mathf.Lerp(_bobAmp, targetBob, 1f - Mathf.Exp(-8f * dt));
            if (onFeet) _bobPhase += speed * c.sway.moveBobFrequencyPerMps * 2f * Mathf.PI * dt;
            float bob = _bobAmp * Mathf.Sin(_bobPhase) * swayScale;

            // FOV: base (zooms when aiming) + speed boost.
            float speedT = Mathf.InverseLerp(ms.walkSpeed, ms.sprintSpeed * 1.5f, speed);
            _fovBoost = Mathf.Lerp(_fovBoost, speedT * c.view.speedFovBoost, 1f - Mathf.Exp(-c.view.fovSmoothing * dt));
            float baseFov = prefs.BaseHorizontalFov(c.view, thirdPerson, _aim);
            float sprintFov = _fovBoost * prefs.CameraMotion * (1f - _aim);
            _cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(baseFov + sprintFov, _cam.aspect);

            Quaternion aim = Quaternion.Euler(input.Pitch, input.Yaw, 0f);
            Quaternion effects = Quaternion.Euler(
                swayPitch * swayScale + _recoil.x + shakeRot.x,
                swayYaw * swayScale + _recoil.y + shakeRot.y,
                shakeRot.z + roll);
            Vector3 eye = motor.InterpolatedEyePosition;

            if (!thirdPerson)
            {
                // The animated torso tucks during a climb. Follow the head vertically
                // without letting head turns or horizontal motion steer the camera.
                float height = motor.IsTraversing && _head
                    ? Mathf.Clamp(_head.position.y - eye.y, -0.85f, 0.12f) : 0f;
                _traversalHeight = Mathf.Lerp(_traversalHeight, height, 1f - Mathf.Exp(-18f * dt));
                eye.y += _traversalHeight;
                _pivotInit = false;
                _camDist = -1f;
                transform.SetPositionAndRotation(eye + Vector3.up * (_dip * motion + bob) + aim * shakePos, aim * effects);
                return;
            }

            _traversalHeight = 0f;
            var f = c.thirdPerson;

            // Vault / mantle / hang / climb: the motor's feet point travels over the obstacle while the
            // animated body is tucked below it, so the fixed-height eye point floats far above the real
            // body. Follow the character's actual head instead, blending in and out.
            bool followBody = f.traversalFollowsBody && _head && motor.IsTraversing;
            _bodyFollow = Mathf.MoveTowards(_bodyFollow, followBody ? 1f : 0f, f.traversalBlendSpeed * dt);
            if (_bodyFollow > 0f && _head)
            {
                float k = _bodyFollow * _bodyFollow * (3f - 2f * _bodyFollow);
                eye = Vector3.Lerp(eye, _head.position + Vector3.up * f.traversalHeadOffset, k);
            }

            // Lagged follow: the point the camera orbits trails the head a little (aim stays instant).
            if (!_pivotInit)
            {
                _pivot = eye;
                _pivotVel = Vector3.zero;
                _pivotInit = true;
            }
            else
            {
                float vx = _pivotVel.x, vy = _pivotVel.y, vz = _pivotVel.z;
                _pivot.x = f.followLagHorizontal > 0f ? Mathf.SmoothDamp(_pivot.x, eye.x, ref vx, f.followLagHorizontal, Mathf.Infinity, dt) : eye.x;
                _pivot.z = f.followLagHorizontal > 0f ? Mathf.SmoothDamp(_pivot.z, eye.z, ref vz, f.followLagHorizontal, Mathf.Infinity, dt) : eye.z;
                _pivot.y = f.followLagVertical > 0f ? Mathf.SmoothDamp(_pivot.y, eye.y, ref vy, f.followLagVertical, Mathf.Infinity, dt) : eye.y;
                _pivotVel = new Vector3(vx, vy, vz);
                Vector3 lag = _pivot - eye;
                if (lag.magnitude > f.maxLagDistance) _pivot = eye + lag.normalized * f.maxLagDistance;
            }

            Vector3 pivot = _pivot + Vector3.up * (_dip * motion * 0.5f + bob);
            Vector3 offset = Vector3.Lerp(f.shoulderOffset, f.aimShoulderOffset, _aim);
            Vector3 toCam = aim * offset;
            float full = toCam.magnitude;
            Vector3 dir = full > 0.0001f ? toCam / full : Vector3.back;

            // Wall collision: pull in fast (never far enough to clip), ease back out slowly.
            float allowed = full;
            int mask = c.collision.mask & ~(1 << motor.gameObject.layer);
            if (full > 0.001f && Physics.SphereCast(pivot, c.collision.radius, dir, out RaycastHit hit, full, mask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0f, hit.distance);
            if (_camDist < 0f) _camDist = allowed;
            else if (allowed < _camDist)
                _camDist = Mathf.Min(Mathf.Lerp(_camDist, allowed, 1f - Mathf.Exp(-c.collision.pullInSpeed * dt)),
                                     allowed + c.collision.radius * 0.75f);
            else
                _camDist = Mathf.Lerp(_camDist, allowed, 1f - Mathf.Exp(-c.collision.easeOutSpeed * dt));
            _camDist = Mathf.Min(_camDist, full);

            transform.SetPositionAndRotation(pivot + dir * _camDist + aim * shakePos, aim * effects);
        }

        void UpdateFeedbackSprings(CameraSettings c, float deltaTime)
        {
            // Small steps keep recoil and vertical dip stable during slow frames.
            float elapsed = Mathf.Min(deltaTime, 0.1f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(elapsed * 240f));
            float step = elapsed / steps;
            float recoilSpeed = Mathf.Max(0.1f, c.recoil.returnSpeed);
            for (int i = 0; i < steps; i++)
            {
                float dipAcceleration = -c.dip.dipStiffness * _dip - c.dip.dipDamping * _dipVel;
                _dipVel += dipAcceleration * step;
                _dip = Mathf.Max(_dip + _dipVel * step, -c.dip.maxLandingDip);

                Vector2 recoilAcceleration = -recoilSpeed * recoilSpeed * _recoil
                    - 2f * c.recoil.damping * recoilSpeed * _recoilVel;
                _recoilVel += recoilAcceleration * step;
                _recoil += _recoilVel * step;
            }
        }

        float Noise(float t, int channel) => (Mathf.PerlinNoise(_seed + channel * 13.7f, t) - 0.5f) * 2f;
    }
}
