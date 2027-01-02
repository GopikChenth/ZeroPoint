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
            pelvis = MannyRig.Find(transform, "pelvis");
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
            // The walk takes can lift a sole by only 5 cm. Use a lower
            // release height at walk speed so each step can establish a new lock.
            float gaitSpeed = Mathf.InverseLerp(motor.walk, motor.run, motor.MovementSpeed);
            float releaseHeight = Mathf.Lerp(.043f, .095f, gaitSpeed);
            left.Sample(ground, motor.environment, smooth, plant, settled, releaseHeight);
            right.Sample(ground, motor.environment, smooth, plant, settled, releaseHeight);
            // During a stride, follow terrain rather than animated ankle lift.
            // At rest, allow both feet to settle without straightening the knees.
            float support = Mathf.Min(left.SupportOffset, right.SupportOffset);
            drop = Mathf.Lerp(drop, Mathf.Min(0, support), 1 - Mathf.Exp(-12 * dt));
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
            Vector3 ankle, lockOffset, filteredPin, normal = Vector3.up;
            float offset, contact;
            public float SupportOffset { get; private set; }

            public Leg(Transform hips, string side)
            {
                thigh = MannyRig.Find(hips, "thigh_" + side);
                knee = MannyRig.Find(thigh, "calf_" + side);
                foot = MannyRig.Find(knee, "foot_" + side);
                ball = MannyRig.Find(foot, "ball_" + side);
            }

            public void Release()
            {
                ReleaseAnchor();
                releasedForStride = wasSettled = false;
                normal = Vector3.up;
                filteredPin = Vector3.zero;
                SupportOffset = offset = contact = 0;
            }

            void ReleaseAnchor()
            {
                planted = false;
                support = null;
                lockOffset = Vector3.zero;
            }

            public void Restore()
            {
                thigh.localRotation = hipPose;
                knee.localRotation = kneePose;
                foot.localRotation = anklePose;
            }

            public void Sample(float ground, int mask, float blend, bool plantFeet, bool settled, float releaseHeight)
            {
                hipPose = thigh.localRotation;
                kneePose = knee.localRotation;
                anklePose = foot.localRotation;
                ankle = foot.position;
                SupportOffset = 0;
                if (!plantFeet) {
                    // Fade the last offset without anchoring to new terrain in midair.
                    ReleaseAnchor();
                    filteredPin = Vector3.Lerp(filteredPin, Vector3.zero, blend);
                    releasedForStride = wasSettled = false;
                    contact = 0;
                    return;
                }
                if (ball)
                {
                    SampleSole(ground, mask, blend, settled, releaseHeight);
                    // A lock can be lost in one frame at toe-off or a tread edge.
                    // Keep the visual correction continuous across that change.
                    filteredPin = Vector3.Lerp(filteredPin, lockOffset, blend);
                    return;
                }
                ReleaseAnchor();
                releasedForStride = false;
                Vector3 origin = new Vector3(ankle.x, ground + .42f, ankle.z);
                float target = 0;
                Vector3 up = Vector3.up;
                if (Physics.Raycast(origin, Vector3.down, out var hit, .80f, mask, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .65f)
                {
                    // Keep the swing phase of the authored gait.
                    contact = 1 - Mathf.InverseLerp(.11f, .26f, ankle.y - ground);
                    target = Mathf.Clamp(hit.point.y - ground, -.26f, .30f) * contact;
                    up = Vector3.Lerp(Vector3.up, hit.normal, contact);
                }
                else contact = 0;
                normal = Vector3.Lerp(normal, up, blend);
                offset = Mathf.Lerp(offset, target, blend);
                SupportOffset = offset * contact;
            }

            void FadeContact(float blend)
            {
                ReleaseAnchor();
                contact = 0;
                normal = Vector3.Lerp(normal, Vector3.up, blend);
                offset = Mathf.Lerp(offset, 0, blend);
            }

            void SampleSole(float ground, int mask, float blend, bool settled, float releaseHeight)
            {
                // Manny's sole is about 8 cm below the ankle and 1 cm below
                // the ball. The toe often stays planted through heel lift.
                Vector3 toe = ball.position - ankle;
                float clearance = Mathf.Min(ankle.y - .08f, ball.position.y - .01f) - ground;
                // Idle takes can hold both soles above the capsule origin.
                // Lock to actual support at rest, and release for the swing
                // only when a stride, turn or stance change is under way.
                float plantHeight = releaseHeight * .4f;
                const float maxDrift = .18f;
                contact = settled ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(plantHeight, releaseHeight, clearance));
                if (contact <= 0 || settled != wasSettled)
                {
                    ReleaseAnchor();
                    releasedForStride = false;
                }
                wasSettled = settled;
                Vector3 point = ankle + toe * .5f;

                bool Probe(Vector3 p, out RaycastHit hit) =>
                    Physics.Raycast(new Vector3(p.x, ground + .55f, p.z), Vector3.down,
                        out hit, 1.05f, mask, QueryTriggerInteraction.Ignore) && hit.normal.y >= .706f;
                bool heelHit = Probe(ankle, out var heel);
                bool toeHit = Probe(ankle + toe, out var front);
                if (!heelHit && !toeHit) { FadeContact(blend); return; }
                var surface = !heelHit || (toeHit && front.point.y > heel.point.y) ? front.transform : heel.transform;

                // Check the surface under the authored foot before applying a lock.
                // A pin from the previous tread must not pull a swinging boot off a step.
                if (planted && support != surface)
                {
                    ReleaseAnchor();
                    releasedForStride = !settled;
                }
                if (!planted && (settled || (!releasedForStride && clearance <= plantHeight)))
                {
                    planted = true;
                    support = surface;
                    anchor = support.InverseTransformPoint(point);
                }
                if (planted)
                {
                    var drift = Vector3.ProjectOnPlane(support.TransformPoint(anchor) - point, Vector3.up);
                    float distance = drift.magnitude;
                    if (distance >= maxDrift)
                    {
                        ReleaseAnchor();
                        releasedForStride = !settled;
                    }
                    else
                    {
                        float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, maxDrift, distance));
                        var pin = drift * (contact * (1 - release));
                        if (!settled) pin = Vector3.ClampMagnitude(pin, .035f);
                        // Use terrain at the pinned foot for the vertical solve, too.
                        bool pinnedHeelHit = Probe(ankle + pin, out var pinnedHeel);
                        bool pinnedToeHit = Probe(ankle + toe + pin, out var pinnedToe);
                        if ((pinnedHeelHit && pinnedHeel.transform == surface) ||
                            (pinnedToeHit && pinnedToe.transform == surface))
                        {
                            lockOffset = pin;
                            heelHit = pinnedHeelHit;
                            toeHit = pinnedToeHit;
                            heel = pinnedHeel;
                            front = pinnedToe;
                        }
                        else
                        {
                            ReleaseAnchor();
                            releasedForStride = !settled;
                        }
                    }
                }

                Vector3 up = heelHit && toeHit ? (heel.normal + front.normal).normalized :
                    heelHit ? heel.normal : front.normal;
                normal = Vector3.Lerp(normal, Vector3.Lerp(Vector3.up, up, contact), blend);
                Vector3 tiltedToe = Quaternion.FromToRotation(Vector3.up, normal) * toe;
                // Sole thickness is measured along the surface normal. Convert
                // it to vertical clearance before comparing the two contacts.
                float height = heelHit ? heel.point.y + .084f / heel.normal.y : float.NegativeInfinity;
                if (toeHit)
                    height = Mathf.Max(height, front.point.y + .016f / front.normal.y -
                        Vector3.Dot(front.normal, tiltedToe - toe) / front.normal.y - tiltedToe.y);
                float correction = Mathf.Clamp(height - ankle.y, -.30f, .32f);
                // Preserve swing height above a lower tread but lift the toe
                // over a higher one even before the heel reaches contact.
                float surfaceY = Mathf.Max(heelHit ? heel.point.y : float.NegativeInfinity,
                    toeHit ? front.point.y : float.NegativeInfinity);
                // Allow for the controller skin on level ground. A low tread
                // can extend a leg down, a passing foot on flat ground cannot.
                float depth = Mathf.Min(0, surfaceY - ground + .035f);
                float supported = settled ? correction : Mathf.Max(depth, correction);
                float target = correction > 0 ? correction : supported * contact;
                offset = Mathf.Lerp(offset, target, target > offset ? 1-(1-blend)*(1-blend) : blend);
                SupportOffset = settled ? offset : Mathf.Max(depth, offset) * contact;
            }

            public void Place(float weight, Vector3 forward)
            {
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, weight)) * foot.rotation;
                Vector3 start = thigh.position;
                Vector3 upper = knee.position - start;
                Vector3 lower = foot.position - knee.position;
                Vector3 reach = ankle + (filteredPin + Vector3.up * offset) * weight - start;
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
