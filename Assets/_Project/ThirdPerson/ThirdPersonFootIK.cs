using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    // Generic clips have no Humanoid IK pass. Apply after animation and before
    // ThirdPersonMotor.LateUpdate reads the wrist for the held prop.
    [DefaultExecutionOrder(-20)]
    public sealed class ThirdPersonFootIK : MonoBehaviour
    {
        ThirdPersonMotor motor;
        Transform pelvis;
        Leg left, right;
        Vector3 original;
        float weight, drop;
        bool applied;

        public void Bind(ThirdPersonMotor owner)
        {
            motor = owner;
            pelvis = transform.Find("Armature/root/pelvis");
            left = new Leg(pelvis, "l");
            right = new Leg(pelvis, "r");
        }

        // Plain C# leg chains are discarded by a Unity script reload.
        void OnEnable()
        {
            if (left != null && right != null) return;
            var owner = GetComponentInParent<ThirdPersonMotor>();
            if (owner) Bind(owner);
        }

        void OnDisable() => Restore();
        void Update() => Restore();

        void Restore()
        {
            if (!applied || !pelvis || left == null || right == null) return;
            pelvis.localPosition = original;
            left.Restore();
            right.Restore();
            applied = false;
        }

        void LateUpdate()
        {
            if (!motor || !pelvis || left == null || right == null) return;
            float dt = Time.deltaTime;
            weight = motor.CanPlantFeet ? Mathf.MoveTowards(weight, 1, dt * 12) : 0;
            if (weight <= .001f)
            {
                drop = left.offset = right.offset = 0;
                return;
            }
            original = pelvis.localPosition;
            float ground = motor.transform.position.y;
            float smooth = 1 - Mathf.Exp(-22 * dt);
            left.Sample(ground, motor.environment, smooth);
            right.Sample(ground, motor.environment, smooth);
            drop = Mathf.Lerp(drop, Mathf.Min(0, Mathf.Min(left.offset, right.offset)), smooth);
            pelvis.position += Vector3.up * (drop * weight);
            left.Place(weight, transform.forward);
            right.Place(weight, transform.forward);
            applied = true;
        }

        sealed class Leg
        {
            readonly Transform thigh, knee, foot;
            Quaternion hipPose, kneePose, anklePose;
            Vector3 ankle, normal = Vector3.up;
            public float offset;

            public Leg(Transform hips, string side)
            {
                thigh = hips.Find("thigh_" + side);
                knee = thigh.Find("calf_" + side);
                foot = knee.Find("foot_" + side);
            }

            public void Restore()
            {
                thigh.localRotation = hipPose;
                knee.localRotation = kneePose;
                foot.localRotation = anklePose;
            }

            public void Sample(float ground, int mask, float blend)
            {
                hipPose = thigh.localRotation;
                kneePose = knee.localRotation;
                anklePose = foot.localRotation;
                ankle = foot.position;
                Vector3 origin = new Vector3(ankle.x, ground + .42f, ankle.z);
                float target = 0;
                Vector3 up = Vector3.up;
                if (Physics.Raycast(origin, Vector3.down, out var hit, .80f, mask, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .65f)
                {
                    // Keep the swing phase of the authored gait.
                    float plant = 1 - Mathf.InverseLerp(.11f, .26f, ankle.y - ground);
                    target = Mathf.Clamp(hit.point.y - ground, -.26f, .30f) * plant;
                    up = Vector3.Lerp(Vector3.up, hit.normal, plant);
                }
                normal = Vector3.Lerp(normal, up, blend);
                offset = Mathf.Lerp(offset, target, blend);
            }

            public void Place(float weight, Vector3 forward)
            {
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, weight)) * foot.rotation;
                Vector3 start = thigh.position;
                Vector3 upper = knee.position - start;
                Vector3 lower = foot.position - knee.position;
                Vector3 reach = ankle + Vector3.up * (offset * weight) - start;
                Vector3 axis = reach.normalized;
                float len = Mathf.Clamp(reach.magnitude, Mathf.Abs(upper.magnitude - lower.magnitude) + .001f,
                    upper.magnitude + lower.magnitude - .0001f);
                Vector3 pole = Vector3.ProjectOnPlane(upper, axis);
                if (pole.sqrMagnitude < .0001f) pole = Vector3.ProjectOnPlane(forward, axis);
                float along = (upper.sqrMagnitude - lower.sqrMagnitude + len * len) / (2 * len);
                float bend = Mathf.Sqrt(Mathf.Max(0, upper.sqrMagnitude - along * along));
                Vector3 joint = start + axis * along + pole.normalized * bend;
                thigh.rotation = Quaternion.FromToRotation(upper, joint - start) * thigh.rotation;
                knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, start + axis * len - joint) * knee.rotation;
                foot.rotation = rotation;
            }
        }
    }
}
