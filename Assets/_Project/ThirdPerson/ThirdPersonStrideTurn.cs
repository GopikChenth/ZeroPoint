using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    [DefaultExecutionOrder(-30)]
    public sealed class ThirdPersonStrideTurn : MonoBehaviour
    {
        [System.NonSerialized] public Vector3 renderOffset;
        Vector3 originalPosition;
        bool interpolated;
        Transform root, spine;
        Vector3 lastVelocity;
        float bank;

        internal void UpdateBank(Vector2 localVelocity, float dt, bool active, float limit)
        {
            var velocity = transform.TransformDirection(new Vector3(localVelocity.x,0,localVelocity.y));
            float turn = active && lastVelocity.sqrMagnitude>4 && velocity.sqrMagnitude>4 && dt>0
                ? Vector3.Dot(velocity-lastVelocity,transform.right)/dt : 0;
            float target = Mathf.Clamp(-turn*.34f,-limit,limit);
            bank = Mathf.Lerp(bank,target,1-Mathf.Exp(-dt*11));
            lastVelocity = active ? velocity : Vector3.zero;
        }
        Quaternion restRotation;
        float travelTail, turnTail;
        public void SuppressRootTravel() => travelTail=.25f;
        public void SuppressTurnRoot() => turnTail=.20f;
        void OnEnable()
        {
            root = MannyRig.Find(transform, "root");
            spine = MannyRig.Find(transform, "spine_01");
            lastVelocity = Vector3.zero;
            bank = 0;
            if (root) restRotation = root.localRotation;
        }

        void Update() => Restore();
        void OnDisable() => Restore();

        void Restore()
        {
            if (interpolated) transform.localPosition = originalPosition;
            interpolated = false;
        }

        void LateUpdate()
        {
            // Apply after Animator evaluation without rolling the controller or camera.
            if (spine && Mathf.Abs(bank)>.01f)
                spine.rotation = Quaternion.AngleAxis(bank,transform.forward)*spine.rotation;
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
                root.localPosition=Vector3.zero;
                travelTail-=Time.deltaTime;
            }
            // ThirdPersonMotor owns the world-space 90-degree turn, including its fade.
            if (root && turnTail>0) {
                root.localRotation = restRotation;
                turnTail -= Time.deltaTime;
            }
        }
    }
}
