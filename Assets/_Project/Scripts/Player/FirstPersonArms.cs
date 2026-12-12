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
        Quaternion _lastLook;
        bool _visible = true, _hasLook;
        RifleHoldPose _riflePose;
        bool _triedRiflePose;
        SecondaryHoldPose _secondaryPose;
        bool _triedSecondaryPose;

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

        void OnDisable()
        {
            _riflePose?.SetVisible(false);
            _secondaryPose?.SetVisible(false);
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
            bool equipped = show && transform.parent && cameraRig.input;
            bool showRifle = equipped && cameraRig.input.SelectedSlot == EquipmentSlot.Primary;
            bool showSecondary = equipped && cameraRig.input.SelectedSlot == EquipmentSlot.Secondary;
            if (showSecondary && !_triedSecondaryPose)
            {
                _triedSecondaryPose = true;
                _secondaryPose = SecondaryHoldPose.CreateViewmodel(transform, _eyeLocal);
            }
            _secondaryPose?.SetVisible(showSecondary);
            if (showRifle && !_triedRiflePose)
            {
                _triedRiflePose = true;
                _riflePose = RifleHoldPose.CreateViewmodel(transform);
            }
            _riflePose?.SetVisible(showRifle);
            if (!show || !transform.parent) return;
            if (viewCamera) viewCamera.fieldOfView = fieldOfView;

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

            Quaternion q = Quaternion.Euler(_sway.x, _sway.y, _sway.y * 0.4f);
            transform.localRotation = q;
            transform.localPosition = q * -Vector3.Scale(_eyeLocal, transform.localScale) + offset;
            if (showRifle) _riflePose?.Apply(cameraRig.input, cameraRig);
            if (showSecondary) _secondaryPose?.Apply(Time.time);
        }
    }
}
