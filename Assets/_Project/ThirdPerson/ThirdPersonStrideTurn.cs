using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    // Turn the animated lower body before foot placement. The shoulder camera
    // and hand targets keep their original facing.
    [DefaultExecutionOrder(-30)]
    public sealed class ThirdPersonStrideTurn : MonoBehaviour
    {
        public float yaw;
        public bool jumping;
        Transform leftFoot, rightFoot;
        Vector3 pelvisPosition;
        bool adjustedJump;
        Transform pelvis, spine, root;
        float turnTail;
        public void SuppressTurnRoot() => turnTail=.20f;
        Quaternion pelvisLocal, spineLocal;
        bool applied;

        void OnEnable()
        {
            root = transform.Find("Armature/root");
            pelvis = transform.Find("Armature/root/pelvis");
            if (pelvis) {
                spine = pelvis.Find("spine_01");
                leftFoot = pelvis.Find("thigh_l/calf_l/foot_l");
                rightFoot = pelvis.Find("thigh_r/calf_r/foot_r");
            }
        }

        void Update() => Restore();
        void OnDisable() => Restore();

        void Restore()
        {
            if (adjustedJump && pelvis) pelvis.localPosition = pelvisPosition;
            adjustedJump = false;
            if (!applied || !spine) return;
            pelvis.localRotation = pelvisLocal;
            spine.localRotation = spineLocal;
            applied = false;
        }

        void LateUpdate()
        {
            if (jumping && leftFoot && rightFoot) {
                // The Generic take contains a deep pelvis dip that cancels the
                // motor's rise. Retain the leg articulation and a little hip
                // motion, with ankle clearance relative to the moving capsule.
                pelvisPosition = pelvis.localPosition;
                float baseY = transform.position.y;
                float hipLift = (baseY + .96f - pelvis.position.y) * .85f;
                float footLift = baseY + .10f - Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                pelvis.position += Vector3.up * Mathf.Max(hipLift, footLift);
                adjustedJump = true;
            }
            // ThirdPersonMotor owns the world-space 90-degree turn, including its fade.
            if (root && turnTail>0) {
                root.localRotation = Quaternion.identity;
                turnTail -= Time.deltaTime;
            }
            if (!spine || Mathf.Abs(yaw) < .01f) return;
            pelvisLocal = pelvis.localRotation;
            spineLocal = spine.localRotation;
            var upper = spine.rotation;
            pelvis.rotation = Quaternion.AngleAxis(yaw, transform.up) * pelvis.rotation;
            spine.rotation = upper;
            applied = true;
        }
    }
}
