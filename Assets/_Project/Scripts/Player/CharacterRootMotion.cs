using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Sends the animation's root motion to PlayerMotor when the current state should use it:
    ///   - states tagged "RootMotion" (vaults, melee, emotes...) in ActionsOnly and Locomotion modes
    ///   - states tagged "Locomotion" (walk/run/sprint/crouch blend trees) in Locomotion mode, on the ground
    /// Air movement, jumps, bunny hops and slides always stay physics-driven.
    /// Must sit on the same GameObject as the Animator.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterRootMotion : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerAnimator playerAnimator;

        static readonly int RootMotionTag = Animator.StringToHash("RootMotion");
        static readonly int LocomotionTag = Animator.StringToHash("Locomotion");

        Animator _anim;

        public bool IsDriving { get; private set; }

        void Awake()
        {
            _anim = GetComponent<Animator>();
            if (!motor) motor = GetComponentInParent<PlayerMotor>();
            if (!playerAnimator) playerAnimator = GetComponentInParent<PlayerAnimator>();
        }

        // Implementing OnAnimatorMove means Unity hands root motion to us instead of moving the transform.
        void OnAnimatorMove()
        {
            if (!motor || !playerAnimator) return;
            var mode = playerAnimator.rootMotionMode;

            var state = _anim.IsInTransition(0) ? _anim.GetNextAnimatorStateInfo(0) : _anim.GetCurrentAnimatorStateInfo(0);
            bool action = state.tagHash == RootMotionTag;
            bool locomotion = state.tagHash == LocomotionTag;

            IsDriving = mode != PlayerAnimator.RootMotionMode.Off &&
                        (action || (mode == PlayerAnimator.RootMotionMode.Locomotion && locomotion));

            motor.PushRootMotion(_anim.deltaPosition, Time.deltaTime, IsDriving);
        }
    }
}
