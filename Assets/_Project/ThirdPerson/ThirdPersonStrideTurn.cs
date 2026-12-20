using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    // Turn the animated lower body before foot placement. The shoulder camera
    // and hand targets keep their original facing.
    [DefaultExecutionOrder(-30)]
    public sealed class ThirdPersonStrideTurn : MonoBehaviour
    {
        public float yaw;
        [System.NonSerialized] public Vector3 renderOffset;
        Vector3 originalPosition;
        bool interpolated;
        public bool jumping, catching;
        public float jumpBlendIn = .16f, jumpBlendOut = .14f;
        Transform leftFoot, rightFoot;
        Vector3 pelvisPosition;
        bool adjustedJump;
        Transform pelvis, spine, root;
        float turnTail, travelTail, jumpLiftWeight;
        public float JumpLiftWeight => jumpLiftWeight;
        public Vector3 AnimatedTravel { get; private set; }
        public Transform TravelRoot => root;
        public void SuppressRootTravel() => travelTail=.25f;
        public void SuppressTurnRoot() => turnTail=.20f;
        public void ClearJumpLift() => jumpLiftWeight=0;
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
        void OnDisable() { Restore(); jumpLiftWeight = 0; }

        void Restore()
        {
            if (interpolated) transform.localPosition = originalPosition;
            interpolated = false;
            if (adjustedJump && pelvis) pelvis.localPosition = pelvisPosition;
            adjustedJump = false;
            if (!applied || !spine) return;
            pelvis.localRotation = pelvisLocal;
            spine.localRotation = spineLocal;
            applied = false;
        }

        void LateUpdate()
        {
            // Keep the rendered rig and camera on the same interpolated pose.
            // The parent CharacterController stays at its simulation position.
            if (renderOffset.sqrMagnitude > 1e-10f) {
                originalPosition = transform.localPosition;
                transform.position += renderOffset;
                interpolated = true;
            }
            // The capsule already follows the traversal path. Strip translation
            // on the animated root through the outgoing crossfade as well.
            if(root && travelTail>0){
                var animated = root.position;
                root.localPosition=Vector3.zero;
                AnimatedTravel = transform.InverseTransformDirection(animated-root.position);
                travelTail-=Time.deltaTime;
            }
            bool wantLift = (jumping || catching) && leftFoot && rightFoot;
            float rate = wantLift ? 1f / Mathf.Max(.04f, catching ? .10f : jumpBlendIn)
                                  : 1f / Mathf.Max(.04f, jumpBlendOut);
            jumpLiftWeight = Mathf.MoveTowards(jumpLiftWeight, wantLift ? 1f : 0f, Time.deltaTime * rate);
            if ((wantLift || jumpLiftWeight > .001f) && leftFoot && rightFoot) {
                // The jump take contains its own rise. Keep the capsule in
                // charge of height and ramp the lift across slide/jump blends.
                pelvisPosition = pelvis.localPosition;
                float baseY = transform.position.y;
                float hipLift = (baseY + .96f - pelvis.position.y) * .85f;
                if(catching)hipLift=Mathf.Min(0,hipLift);
                float footLift = baseY + .10f - Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                pelvis.position += Vector3.up * (Mathf.Max(hipLift, footLift) * jumpLiftWeight);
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
