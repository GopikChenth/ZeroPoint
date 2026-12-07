using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Keeps the feet on the ground: each foot raycasts down and is moved onto stairs, slopes and ledges,
    /// tilted to the surface, and the hips drop so the lower foot can reach.
    /// The animation's own foot lift is preserved, so walking/running cycles still swing normally.
    /// Must sit on the same GameObject as the Animator (needs the IK Pass enabled on the layer).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FootPlacementIK : MonoBehaviour
    {
        public PlayerMotor motor;
        public LayerMask groundMask = Physics.DefaultRaycastLayers;

        [Header("Reach")]
        [Tooltip("Ray starts this far above the character's feet level.")]
        public float rayStartHeight = 0.5f;
        [Tooltip("Furthest a foot can reach down (e.g. a step below).")]
        public float maxStepDown = 0.45f;
        [Tooltip("Furthest a foot can be raised (e.g. a step above).")]
        public float maxStepUp = 0.45f;

        [Header("Feel")]
        public bool alignToSlope = true;
        [Tooltip("A foot lifted this high (m) by the animation no longer tilts to the ground.")]
        public float liftForNoTilt = 0.12f;
        public float footSmoothing = 20f;
        public float pelvisSmoothing = 12f;
        [Tooltip("How fast IK blends in on landing / out when airborne (per second).")]
        public float weightSpeed = 8f;

        public bool debugDraw;

        Animator _anim;
        float _weight, _pelvis, _offsetL, _offsetR;

        void Awake()
        {
            _anim = GetComponent<Animator>();
            if (!motor) motor = GetComponentInParent<PlayerMotor>();
            if (motor) groundMask &= ~(1 << motor.gameObject.layer);
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;
            float dt = Time.deltaTime;
            bool grounded = !motor || motor.IsGrounded;
            _weight = Mathf.MoveTowards(_weight, grounded ? 1f : 0f, weightSpeed * dt);
            if (_weight <= 0.001f)
            {
                _pelvis = _offsetL = _offsetR = 0f;
                return;
            }

            float groundY = transform.position.y;
            Solve(AvatarIKGoal.LeftFoot, _anim.leftFeetBottomHeight, groundY, dt, ref _offsetL, out Vector3 lPos, out Quaternion lRot);
            Solve(AvatarIKGoal.RightFoot, _anim.rightFeetBottomHeight, groundY, dt, ref _offsetR, out Vector3 rPos, out Quaternion rRot);

            // Drop the hips so the lower foot can reach its step (never raise them).
            float targetPelvis = Mathf.Min(_offsetL, _offsetR, 0f);
            _pelvis = Mathf.Lerp(_pelvis, targetPelvis, 1f - Mathf.Exp(-pelvisSmoothing * dt));
            _anim.bodyPosition += Vector3.up * (_pelvis * _weight);

            Apply(AvatarIKGoal.LeftFoot, lPos, lRot);
            Apply(AvatarIKGoal.RightFoot, rPos, rRot);
        }

        void Solve(AvatarIKGoal goal, float feetBottom, float groundY, float dt, ref float offset, out Vector3 pos, out Quaternion rot)
        {
            Vector3 animPos = _anim.GetIKPosition(goal);
            Quaternion animRot = _anim.GetIKRotation(goal);
            float lift = Mathf.Max(0f, animPos.y - feetBottom - groundY); // how high the animation lifts this foot

            float target = 0f;
            Vector3 normal = Vector3.up;
            var origin = new Vector3(animPos.x, groundY + rayStartHeight, animPos.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayStartHeight + maxStepDown, groundMask, QueryTriggerInteraction.Ignore))
            {
                target = Mathf.Clamp(hit.point.y - groundY, -maxStepDown, maxStepUp);
                normal = hit.normal;
                if (debugDraw) Debug.DrawLine(origin, hit.point, Color.green);
            }
            else if (debugDraw) Debug.DrawRay(origin, Vector3.down * (rayStartHeight + maxStepDown), Color.red);

            offset = Mathf.Lerp(offset, target, 1f - Mathf.Exp(-footSmoothing * dt));
            pos = animPos + Vector3.up * offset;

            float tilt = alignToSlope ? 1f - Mathf.Clamp01(lift / Mathf.Max(0.01f, liftForNoTilt)) : 0f;
            rot = Quaternion.Slerp(animRot, Quaternion.FromToRotation(Vector3.up, normal) * animRot, tilt);
        }

        void Apply(AvatarIKGoal goal, Vector3 pos, Quaternion rot)
        {
            _anim.SetIKPositionWeight(goal, _weight);
            _anim.SetIKRotationWeight(goal, _weight);
            _anim.SetIKPosition(goal, pos);
            _anim.SetIKRotation(goal, rot);
        }
    }
}
