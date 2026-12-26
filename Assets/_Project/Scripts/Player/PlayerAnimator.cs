using UnityEngine;

namespace ZeroPoint.Player
{
    // Scene entry point. The loadout supplies the only gameplay Animator and rig.
    [DefaultExecutionOrder(50)]
    public class PlayerAnimator : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerInputReader input;
        public PlayerCameraRig cameraRig;

        void Start()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!input) input = GetComponent<PlayerInputReader>();
            if (!cameraRig) cameraRig = FindAnyObjectByType<PlayerCameraRig>();
            if (!input || !motor)
            {
                Debug.LogError("Missing player input or motor.", this);
                return;
            }
            ZeroPoint.ThirdPerson.PlayerSetup.Activate(this);
        }
    }
}
