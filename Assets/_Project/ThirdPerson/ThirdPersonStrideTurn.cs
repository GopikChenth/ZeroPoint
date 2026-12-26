using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    [DefaultExecutionOrder(-30)]
    public sealed class ThirdPersonStrideTurn : MonoBehaviour
    {
        [System.NonSerialized] public Vector3 renderOffset;
        Vector3 originalPosition;
        bool interpolated;
        Transform root;
        float travelTail, turnTail;
        public void SuppressRootTravel() => travelTail=.25f;
        public void SuppressTurnRoot() => turnTail=.20f;
        void OnEnable()
        {
            root = transform.Find("Manny/root");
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
                root.localRotation = Quaternion.identity;
                turnTail -= Time.deltaTime;
            }
        }
    }
}
