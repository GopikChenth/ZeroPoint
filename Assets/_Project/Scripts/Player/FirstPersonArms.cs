using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// First-person arms ("viewmodel"). Sits on the FP_Arms model, which is a child of the Viewmodel Camera:
    /// an overlay camera that draws only the Viewmodel layer on top of the world, with its own field of view,
    /// so the arms never clip into walls and don't stretch when the game FOV changes.
    ///
    /// The model's `camera` bone marks where the eyes are; the arms are placed so that bone sits exactly on
    /// the camera. Shown only in first person (V toggles the view). Adds a little look sway.
    /// Set up by Zero_Point > Setup First-Person Arms.
    /// </summary>
    [DefaultExecutionOrder(200)] // after PlayerCameraRig has placed the camera
    public class FirstPersonArms : MonoBehaviour
    {
        public PlayerCameraRig cameraRig;
        [Tooltip("The overlay camera that draws the arms.")]
        public Camera viewCamera;
        [Tooltip("The model's `camera` bone: the point that is lined up with the camera.")]
        public Transform cameraBone;

        [Header("View")]
        [Tooltip("Vertical field of view of the arms camera. Independent of the game FOV.")]
        [Range(30f, 90f)] public float fieldOfView = 60f;
        [Tooltip("Moves the arms relative to the camera (right, up, forward), in metres.")]
        public Vector3 offset;

        [Header("Look sway")]
        [Tooltip("How far the arms trail behind when you turn: degrees of lag per 100 degrees/second of turning.")]
        public float swayPer100DegPerSecond = 1.2f;
        [Tooltip("Largest sway angle in degrees.")]
        public float maxSway = 4f;
        [Tooltip("How quickly the arms catch up. Higher = stiffer.")]
        public float swaySmoothing = 10f;

        Renderer[] _renderers;
        Vector3 _eyeLocal;
        Vector2 _sway;
        float _stride, _sprint, _tactical, _air, _landing, _switch, _slide;
        EquipmentSlot _shownSlot;
        bool _wasAirborne;
        // Both exported rigs have the same clavicle and arm hierarchy.
        readonly System.Collections.Generic.List<(Transform body, Transform view, Vector3 rest)> _armPairs = new();
        bool _wasTraversing;
        Quaternion _lastLook;
        bool _visible = true, _hasLook;
        RifleHoldPose _riflePose;
        bool _triedRiflePose;
        readonly SecondaryHoldPose _secondaryPose = new SecondaryHoldPose();

        void Awake()
        {
            if (!cameraRig) cameraRig = FindAnyObjectByType<PlayerCameraRig>();
            if (!viewCamera) viewCamera = GetComponentInParent<Camera>();
            if (!cameraBone)
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == "camera") { cameraBone = t; break; }
            _renderers = GetComponentsInChildren<Renderer>(true);
            // Where the eyes are inside the model. The camera bone is never animated, so reading it once is enough.
            _eyeLocal = cameraBone ? transform.InverseTransformPoint(cameraBone.position) : Vector3.zero;
        }

        void LinkArms(Transform body, Transform view)
        {
            if (!body || !view || view.name == "HK416_Anchor") return;
            _armPairs.Add((body, view, view.localPosition));
            foreach (Transform child in view)
                LinkArms(body.Find(child.name), child);
        }

        void FollowTraversal(PlayerMotor motor)
        {
            if (_armPairs.Count == 0)
            {
                var player = motor.GetComponent<PlayerAnimator>();
                if (!player || !player.model) return;
                const string path = "Armature/root/pelvis/spine_01/spine_02/spine_03/clavicle_";
                LinkArms(player.model.Find(path + "l"), transform.Find(path + "l"));
                LinkArms(player.model.Find(path + "r"), transform.Find(path + "r"));
            }
            // Parent first. Project the same animated hands through the world
            // camera's FOV so turning the head does not pull them off the ledge.
            foreach (var pair in _armPairs)
                pair.view.SetPositionAndRotation(pair.body.position, pair.body.rotation);
            _wasTraversing = true;
        }

        void Update()
        {
            // Undo world-space offsets before FP_Idle evaluates again. Its
            // rotation-only tracks do not restore translated shoulders.
            if (!_wasTraversing) return;
            foreach (var pair in _armPairs) pair.view.localPosition = pair.rest;
            _wasTraversing = false;
        }

        void OnDisable()
        {
            _riflePose?.SetVisible(false);
            _secondaryPose.Hide();
        }

        void LateUpdate()
        {
            bool show = cameraRig && cameraRig.viewMode == PlayerCameraRig.ViewMode.FirstPerson;
            if (show != _visible)
            {
                _visible = show;
                foreach (var r in _renderers) r.enabled = show;
                if (viewCamera) viewCamera.enabled = show;
                _hasLook = false;
                _sway = Vector2.zero;
            }
            var motor = show ? cameraRig.motor : null;
            bool traversal = motor && motor.IsTraversing;
            bool rolling = motor && motor.IsDodging;
            if (show && cameraRig.input)
            {
                var slot = cameraRig.input.SelectedSlot;
                if (_shownSlot != 0 && _shownSlot != slot) _switch = 1f;
                _shownSlot = slot;
            }
            bool equipped = show && transform.parent && cameraRig.input && !traversal && !rolling;
            bool showRifle = equipped && cameraRig.input.SelectedSlot == EquipmentSlot.Primary;
            bool showSecondary = equipped && cameraRig.input.SelectedSlot == EquipmentSlot.Secondary;
            if (showSecondary) _secondaryPose.Show(transform, cameraRig.input.Secondary, viewmodel: true);
            else _secondaryPose.Hide();
            if (showRifle && !_triedRiflePose)
            {
                _triedRiflePose = true;
                _riflePose = RifleHoldPose.CreateViewmodel(transform);
            }
            _riflePose?.SetVisible(showRifle);
            if (!show || !transform.parent) return;
            if (viewCamera) viewCamera.fieldOfView = traversal ? cameraRig.VerticalFov : fieldOfView;
            if (traversal)
            {
                _hasLook = false;
                _sway = Vector2.zero;
                _stride = _sprint = _air = _tactical = _slide = _switch = _landing = 0f;
                _wasAirborne = false;
                FollowTraversal(motor);
                return;
            }

            // Look sway: the arms lag a little behind the view and catch up.
            Quaternion look = transform.parent.rotation;
            float dt = Time.deltaTime;
            if (_hasLook && dt > 0f)
            {
                Vector3 turned = (Quaternion.Inverse(_lastLook) * look).eulerAngles;
                float yawRate = Mathf.DeltaAngle(0f, turned.y) / dt;
                float pitchRate = Mathf.DeltaAngle(0f, turned.x) / dt;
                Vector2 target = new Vector2(-pitchRate, -yawRate) * (swayPer100DegPerSecond / 100f);
                target = Vector2.ClampMagnitude(target, maxSway);
                _sway = Vector2.Lerp(_sway, target, 1f - Mathf.Exp(-swaySmoothing * dt));
            }
            _lastLook = look;
            _hasLook = true;

            // Use the camera's step phase and player motion preference. Dampen
            // lag as zoom settles instead of swaying twice on every look input.
            float aim = cameraRig.AimAmount;
            float motion = cameraRig.input ? cameraRig.input.AimSettings.CameraMotion : 1f;
            float weight = motion * Mathf.Lerp(0.6f, 0.08f, aim);
            float k = 1f - Mathf.Exp(-12f * dt);
            float pace = motor && motor.IsGrounded && !motor.IsSliding && !rolling
                ? Mathf.Clamp01(motor.HorizontalSpeed / Mathf.Max(0.1f, motor.settings.sprintSpeed)) : 0f;
            _stride = Mathf.Lerp(_stride, pace, k);
            _sprint = Mathf.Lerp(_sprint, motor && motor.IsSprinting && showRifle ? 1f : 0f, k);
            float phase = cameraRig.StepPhase;
            Vector3 travel = new Vector3(Mathf.Sin(phase * 0.5f) * 0.009f,
                -Mathf.Sin(phase) * 0.006f, 0f) * (_stride * motion * (1f - aim));
            float lower = _sprint * (1f - aim);
            travel.y -= lower * 0.035f;
            // These offsets belong to the overlay only. The world camera stays level.
            bool airborne = motor && !motor.IsGrounded;
            if (_wasAirborne && !airborne) _landing = 1f;
            _wasAirborne = airborne;
            _landing = Mathf.MoveTowards(_landing, 0f, dt * 5f);
            _switch = Mathf.MoveTowards(_switch, 0f, dt * 3f);
            _slide = Mathf.Lerp(_slide, motor && motor.IsSliding ? 1f : 0f, k);
            _air = Mathf.Lerp(_air, airborne ? Mathf.Clamp(motor.Velocity.y / 6f, -1f, 1f) : 0f, k);
            _tactical = Mathf.Lerp(_tactical, motor && motor.IsTacticalSprinting ? 1f : 0f, k);
            float dip = Mathf.SmoothStep(0f, 1f, _switch);
            float roll = rolling ? Mathf.Sin(Mathf.PI * motor.DodgeProgress) : 0f;
            float effect = motion * (1f - aim);
            travel += new Vector3(-0.03f * _tactical, 0.065f * _tactical - 0.04f * _slide
                - 0.04f * _landing - 0.025f * _air - 0.12f * roll, -0.025f * _tactical) * effect;
            travel.y -= 0.14f * dip;
            Quaternion q = Quaternion.Euler(_sway.x * weight + lower * 7f + 15f * dip
                + (5f * _air + 6f * _landing - 18f * _tactical) * effect, _sway.y * weight,
                _sway.y * weight * 0.25f + (12f * _tactical - 6f * _slide + 12f * roll) * effect);
            transform.localRotation = q;
            transform.localPosition = q * -Vector3.Scale(_eyeLocal, transform.localScale) + offset + travel;
            if (showRifle) _riflePose?.Apply(cameraRig.input, cameraRig);
        }
    }
}
