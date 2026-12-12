using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Consume Animator displacement so locomotion stays in place. Only explicit
    /// action states can contribute displacement to the motor.
    /// Must sit on the same GameObject as the Animator.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterRootMotion : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerAnimator playerAnimator;

        static readonly int RootMotionTag = Animator.StringToHash("RootMotion");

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
            // A crossfade includes displacement from both clips. Never pass a
            // locomotion clip's contribution through an action transition.
            IsDriving = playerAnimator.rootMotionMode == PlayerAnimator.RootMotionMode.ActionsOnly &&
                        _anim.GetCurrentAnimatorStateInfo(0).tagHash == RootMotionTag &&
                        (!_anim.IsInTransition(0) || _anim.GetNextAnimatorStateInfo(0).tagHash == RootMotionTag);
            motor.PushRootMotion(_anim.deltaPosition, Time.deltaTime, IsDriving);
        }

        void OnDisable()
        {
            IsDriving = false;
            if (motor) motor.PushRootMotion(Vector3.zero, 0f, false);
        }
    }
}
