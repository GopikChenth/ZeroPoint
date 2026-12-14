using UnityEngine;

namespace TPSKit
{
    // Turn the animated lower body before foot placement. The shoulder camera
    // and hand targets keep their original facing.
    [DefaultExecutionOrder(-30)]
    public sealed class KitStrideTurn : MonoBehaviour
    {
        public float yaw;
        Transform pelvis, spine, root;
        float turnTail;
        public void SuppressTurnRoot() => turnTail=.20f;
        Quaternion pelvisLocal, spineLocal;
        bool applied;

        void OnEnable()
        {
            root = transform.Find("Armature/root");
            pelvis = transform.Find("Armature/root/pelvis");
            if (pelvis) spine = pelvis.Find("spine_01");
        }

        void Update() => Restore();
        void OnDisable() => Restore();

        void Restore()
        {
            if (!applied || !spine) return;
            pelvis.localRotation = pelvisLocal;
            spine.localRotation = spineLocal;
            applied = false;
        }

        void LateUpdate()
        {
            // KitMotor owns the world-space 90-degree turn, including its fade.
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
