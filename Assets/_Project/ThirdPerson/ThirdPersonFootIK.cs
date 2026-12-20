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
        public bool LeftPlanted => applied && left.planted;
        public bool RightPlanted => applied && right.planted;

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

        void OnDisable() { Restore(); Release(); }
        void Release()
        {
            weight = drop = 0;
            left?.Release();
            right?.Release();
        }
        void Update() => Restore();

        void Restore()
        {
            if (!applied || !pelvis || left == null || right == null) return;
            pelvis.localPosition = original;
            left.Restore();
            right.Restore();
            applied = false;
        }

        void LateUpdate() => Solve(Time.deltaTime);

        void Solve(float dt)
        {
            if (!motor || !pelvis || left == null || right == null) return;
            bool plant = motor.CanPlantFeet;
            weight = plant ? Mathf.MoveTowards(weight, 1, dt * 12) :
                motor.InAction || motor.IsProne ? 0 : Mathf.MoveTowards(weight, 0, dt * 16);
            if (weight <= .001f)
            {
                Release();
                return;
            }
            original = pelvis.localPosition;
            float ground = transform.position.y;
            float smooth = 1 - Mathf.Exp(-22 * dt);
            bool settled = plant && motor.SettledFeet;
            left.Sample(ground, motor.environment, smooth, plant, settled);
            right.Sample(ground, motor.environment, smooth, plant, settled);
            drop = Mathf.Lerp(drop, Mathf.Min(0, Mathf.Min(left.offset, right.offset)), smooth);
            pelvis.position += Vector3.up * (drop * weight);
            left.Place(weight, transform.forward);
            right.Place(weight, transform.forward);
            applied = true;
        }

        sealed class Leg
        {
            readonly Transform thigh, knee, foot, ball;
            Vector3 anchor;
            Transform support;
            public bool planted { get; private set; }
            bool releasedForStride, wasSettled;
            Quaternion hipPose, kneePose, anklePose;
            Vector3 ankle, normal = Vector3.up;
            public float offset;

            public Leg(Transform hips, string side)
            {
                thigh = hips.Find("thigh_" + side);
                knee = thigh.Find("calf_" + side);
                foot = knee.Find("foot_" + side);
                ball = foot.Find("ball_" + side);
            }

            public void Release()
            {
                planted = releasedForStride = wasSettled = false;
                normal = Vector3.up;
                offset = 0;
            }

            public void Restore()
            {
                thigh.localRotation = hipPose;
                knee.localRotation = kneePose;
                foot.localRotation = anklePose;
            }

            public void Sample(float ground, int mask, float blend, bool plantFeet, bool settled)
            {
                hipPose = thigh.localRotation;
                kneePose = knee.localRotation;
                anklePose = foot.localRotation;
                ankle = foot.position;
                if (!plantFeet) {
                    // Fade the last offset without anchoring to new terrain in midair.
                    planted = releasedForStride = false;
                    return;
                }
                if (ball)
                {
                    SampleSole(ground, mask, blend, settled);
                    return;
                }
                planted = releasedForStride = false;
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

            void FadeContact(float blend)
            {
                planted = releasedForStride = false;
                ankle = foot.position;
                normal = Vector3.Lerp(normal, Vector3.up, blend);
                offset = Mathf.Lerp(offset, 0, blend);
            }

            void SampleSole(float ground, int mask, float blend, bool settled)
            {
                // Alpha's sole is about 10 cm below the ankle and 3 cm below
                // the ball. The toe often stays planted through heel lift.
                Vector3 toe = ball.position - ankle;
                float clearance = Mathf.Min(ankle.y - .10f, ball.position.y - .03f) - ground;
                // Idle takes can hold both soles above the capsule origin.
                // Lock to actual support at rest, and release for the swing
                // only when a stride, turn or stance change is under way.
                float contact = settled ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.045f, .115f, clearance));
                if (contact <= 0 || settled != wasSettled) planted = releasedForStride = false;
                wasSettled = settled;
                Vector3 point = ankle + toe * .5f;
                if (planted && support)
                {
                    var drift = Vector3.ProjectOnPlane(support.TransformPoint(anchor) - point, Vector3.up);
                    float distance = drift.magnitude;
                    if (distance > .20f) { planted = false; releasedForStride = !settled; }
                    else ankle += Vector3.ClampMagnitude(drift, .10f) * contact *
                        (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .20f, distance)));
                }

                bool Probe(Vector3 p, out RaycastHit hit) =>
                    Physics.Raycast(new Vector3(p.x, ground + .55f, p.z), Vector3.down,
                        out hit, 1.05f, mask, QueryTriggerInteraction.Ignore) && hit.normal.y >= .706f;
                bool heelHit = Probe(ankle, out var heel);
                bool toeHit = Probe(ankle + toe, out var front);
                if (!heelHit && !toeHit) { FadeContact(blend); return; }
                var surface = !heelHit || (toeHit && front.point.y > heel.point.y) ? front.transform : heel.transform;
                if (!planted || support != surface) {
                    planted = settled || (!releasedForStride && clearance <= .05f);
                    support = surface;
                    if (planted) anchor = support.InverseTransformPoint(point);
                }

                Vector3 up = heelHit && toeHit ? (heel.normal + front.normal).normalized :
                    heelHit ? heel.normal : front.normal;
                normal = Vector3.Lerp(normal, Vector3.Lerp(Vector3.up, up, contact), blend);
                Vector3 tiltedToe = Quaternion.FromToRotation(Vector3.up, normal) * toe;
                // Sole thickness is measured along the surface normal. Convert
                // it to vertical clearance before comparing the two contacts.
                float height = heelHit ? heel.point.y + .106f / heel.normal.y : float.NegativeInfinity;
                if (toeHit)
                    height = Mathf.Max(height, front.point.y + .032f / front.normal.y -
                        Vector3.Dot(front.normal, tiltedToe - toe) / front.normal.y - tiltedToe.y);
                float correction = Mathf.Clamp(height - ankle.y, -.30f, .32f);
                // Preserve swing height above a lower tread but lift the toe
                // over a higher one even before the heel reaches contact.
                float target = correction > 0 ? correction : correction * contact;
                offset = Mathf.Lerp(offset, target, target > offset ? 1-(1-blend)*(1-blend) : blend);
            }

            public void Place(float weight, Vector3 forward)
            {
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, weight)) * foot.rotation;
                Vector3 start = thigh.position;
                Vector3 upper = knee.position - start;
                Vector3 lower = foot.position - knee.position;
                Vector3 reach = ankle + Vector3.ProjectOnPlane(foot.position - ankle, Vector3.up) * (1 - weight) + Vector3.up * (offset * weight) - start;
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
