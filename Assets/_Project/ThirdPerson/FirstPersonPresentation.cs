using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZeroPoint.Player;

namespace ZeroPoint.ThirdPerson
{
    // The body Animator is the source for both views. Keep a separate pair of
    // arms on the overlay so the camera never clips the shoulders or a wall.
    internal sealed class FirstPersonPresentation
    {
        readonly ThirdPersonMotor motor;
        readonly ThirdPersonCombat combat;
        readonly FirstPersonArms rig;
        readonly Transform eye;
        readonly Arm left, right;
        readonly GameObject knife;
        readonly List<(Renderer renderer, ShadowCastingMode shadows)> body = new();
        readonly List<(Renderer renderer, int layer, ShadowCastingMode shadows)> weapons = new();
        readonly int layer;
        int slot, shots;
        float phase, pace, sprint, tactical, slide, airborne, landing, fall, draw, recoil, handling, ads, low;
        Vector2 lag;
        public bool Active { get; private set; }

        public FirstPersonPresentation(ThirdPersonMotor motor, FirstPersonArms rig)
        {
            this.motor = motor;
            this.rig = rig;
            combat = motor.combat;
            eye = motor.view.transform;
            layer = rig.gameObject.layer;
            left = new Arm(motor.body.transform, rig.transform, "l");
            right = new Arm(motor.body.transform, rig.transform, "r");
            knife=KnifeGrip.Attach(rig.transform);
            if(knife){
                knife.layer=layer;
                knife.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                knife.SetActive(false);
            }
            foreach (var r in motor.body.GetComponentsInChildren<Renderer>(true))
                body.Add((r, r.shadowCastingMode));
            foreach (var item in combat.items)
                foreach (var r in item.visual.GetComponentsInChildren<Renderer>(true))
                    weapons.Add((r, r.gameObject.layer, r.shadowCastingMode));
        }

        public void SetActive(bool show)
        {
            if (show == Active || !rig || !rig.viewCamera || !left.Valid || !right.Valid) return;
            Active = show;
            if (show)
            {
                // The old PlayerMotor and idle controller must not also write the rig.
                rig.enabled = false;
                var animator = rig.GetComponent<Animator>();
                if (animator) animator.enabled = false;
                rig.gameObject.SetActive(true);
                slot = combat.current;
                shots = combat.shots;
                draw = .65f;
                pace = sprint = tactical = slide = airborne = landing = fall = recoil = handling = ads = low = 0;
                lag = Vector2.zero;
            }
            else rig.gameObject.SetActive(false);
            rig.viewCamera.enabled = show;
            foreach (var part in body)
                if (part.renderer) part.renderer.shadowCastingMode = show ? ShadowCastingMode.ShadowsOnly : part.shadows;
            foreach (var part in weapons)
            {
                if (!part.renderer) continue;
                part.renderer.gameObject.layer = show ? layer : part.layer;
                part.renderer.shadowCastingMode = show ? ShadowCastingMode.Off : part.shadows;
            }
        }

        public void Pose(float dt, ThirdPersonInput input, float speed, float vertical, bool grounded,
            float aim, bool crouched)
        {
            if (!Active || !rig) return;
            left.Sample();
            right.Sample();
            if(knife)knife.SetActive(combat.KnifeEquipped && !motor.Traversing);
            if (motor.Traversing)
            {
                // Match the world projection while the wrists are pinned to the ledge.
                rig.viewCamera.fieldOfView = motor.view.fieldOfView;
                fall = airborne = 0;
                draw = .75f;
                return;
            }
            bool unarmed = combat.current >= combat.items.Length;
            bool action = combat.Reloading || combat.MeleeActive || combat.Inspecting;
            bool rolling = motor.InAction && !motor.IsSliding;
            float k = 1 - Mathf.Exp(-14 * dt);
            float target = grounded && !motor.InAction && !motor.IsDiving ? Mathf.Clamp01(speed / motor.run) : 0;
            pace = Mathf.Lerp(pace, target, k);
            phase = Mathf.Repeat(phase + dt * Mathf.Lerp(7, 12, pace), 2 * Mathf.PI);
            sprint = Mathf.Lerp(sprint, motor.IsSprinting && !action ? 1 : 0, k);
            tactical = Mathf.Lerp(tactical, motor.IsTacticalSprinting ? 1 : 0, k);
            low = Mathf.Lerp(low, motor.IsProne || motor.IsDiving ? 1 : crouched ? .4f : 0, k);
            slide = Mathf.Lerp(slide, motor.IsSliding ? 1 : 0, k);
            airborne = Mathf.Lerp(airborne, grounded ? 0 : 1, k);
            landing *= Mathf.Exp(-12 * dt);
            if (!grounded) fall = Mathf.Max(fall, -vertical);
            else if (fall > 0)
            {
                landing = Mathf.InverseLerp(2, 9, fall);
                fall = 0;
            }
            if (slot != combat.current)
            {
                slot = combat.current;
                draw = 1;
                recoil = handling = ads = 0;
            }
            draw = Mathf.MoveTowards(draw, rolling ? 1 : 0, dt * (rolling ? 9 : 3.4f));
            recoil *= Mathf.Exp(-19 * dt);
            if (combat.shots != shots)
            {
                recoil = 1;
                shots = combat.shots;
            }
            handling = Mathf.Lerp(handling, action ? 1 : 0, k);
            ads = Mathf.MoveTowards(ads, action || unarmed || motor.IsTacStance ? 0 : aim, dt * 9);
            float focus = Mathf.SmoothStep(0, 1, ads);
            rig.viewCamera.fieldOfView = Mathf.Lerp(rig.fieldOfView, 53, focus);
            lag = Vector2.Lerp(lag, Vector2.ClampMagnitude(input.look / Mathf.Max(.01f, dt * 175), 1), k);
            float step = Mathf.Sin(phase) * pace;
            float bounce = Mathf.Sin(phase * 2) * pace;
            float lift = airborne * Mathf.Clamp(vertical / 5, -1, 1);
            float lower = Mathf.SmoothStep(0, 1, draw);
            var move = new Vector3(step * (.012f + sprint * .018f) - lag.x * .012f,
                bounce * .012f + Mathf.Sin(Time.time * 2.4f) * .003f - lift * .035f - landing * .065f
                - slide * .027f - low * .014f - lag.y * .009f, -.025f * airborne);
            move *= Mathf.Lerp(1, .08f, focus);
            move.y -= lower * .32f;
            if (unarmed)
            {
                Fist(left, -1, move, step);
                Fist(right, 1, move, step);
                return;
            }

            var item = combat.items[slot];
            var prop = item.visual.transform;
            bool pistol = item.label == "Pistol", shotgun = item.label == "Shotgun";
            // Sight heights and stock clearances are in the three props' local spaces.
            float sight = pistol ? .126f : shotgun ? .147f : .166f;
            Vector3 hip = pistol ? new Vector3(.137f, -.223f, .52f) :
                shotgun ? new Vector3(.159f, -.227f, .415f) : new Vector3(.169f, -.238f, .401f);
            Vector3 center = new Vector3(0, -sight, pistol ? .548f : shotgun ? .472f : .389f);
            Vector3 local = Vector3.Lerp(hip, center, focus) + move;
            local += new Vector3(-.035f, -.047f, -.026f) * sprint;
            local += new Vector3(.115f, .057f, .068f) * tactical;
            local.z -= recoil * (shotgun ? .065f : pistol ? .038f : .045f);
            var angles = new Vector3(4 + bounce + lag.y * 1.6f, -6 - lag.x * 2.1f,
                -3 - input.move.x * pace * 4 - slide * 13) * (1 - focus);
            angles += new Vector3(14, -26, -15) * sprint + new Vector3(-63, 29, 29) * tactical;
            angles.x += 25 * lower - recoil * (pistol ? 10 : shotgun ? 8 : 4) * (1 - .66f * focus);
            angles.z -= motor.IsTacStance ? motor.slideSettings.tacStanceCant : 0;
            Quaternion rotation = Quaternion.Euler(angles);
            // Retain the authored hand-to-weapon relationship during reloads,
            // inspection and melee, including animated magazine and bolt motion.
            if (handling > .001f)
            {
                var authored = Quaternion.Inverse(motor.transform.rotation) * prop.rotation;
                var reach = motor.transform.InverseTransformPoint(prop.position);
                var shift = new Vector3(reach.x - .13f, reach.y - 1.28f, reach.z - .46f);
                local += Vector3.ClampMagnitude(shift, .115f) * handling;
                rotation = Quaternion.Slerp(rotation, authored, handling * .80f);
            }
            var targetRotation = eye.rotation * rotation;
            var targetPosition = eye.TransformPoint(local);
            var delta = targetRotation * Quaternion.Inverse(prop.rotation);
            right.Grip(eye, prop.position, targetPosition, delta, 1);
            // Only release the support hand for the authored manipulation.
            // Empty-handed dive and jump clips would otherwise pull it off the barrel.
            var support = targetPosition + targetRotation * ThirdPersonCombat.SupportPosition(item);
            var wrist = targetRotation * ThirdPersonCombat.SupportRotation(item);
            left.Place(eye, Vector3.Lerp(support, targetPosition + delta * (left.Source.position - prop.position), handling),
                Quaternion.Slerp(wrist, delta * left.Source.rotation, handling), -1);
            prop.SetPositionAndRotation(targetPosition, targetRotation);
        }

        void Fist(Arm arm, float side, Vector3 motion, float step)
        {
            var guard = new Vector3(side * (.184f + sprint * .045f),
                -.17f + side * step * .069f - slide * .06f, .366f + side * step * .095f);
            // Extend through the same contact frame as the gameplay strike.
            float t = combat.MeleeElapsed;
            float contact = motor.IsProne ? .38f : .30f;
            float strike = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, contact, t)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(contact, contact + .30f, t)));
            if (side > 0) guard = Vector3.Lerp(guard, new Vector3(.029f, -.035f, .595f), strike);
            else guard += new Vector3(-.04f, -.065f, -.06f) * strike;
            arm.Raise(eye, guard + motion, side, side > 0 ? strike : 0, airborne,side>0 && combat.KnifeEquipped);
        }

        sealed class Arm
        {
            readonly List<(Transform source, Transform target)> bones = new();
            readonly List<(Transform bone, float angle)> fingers = new();
            readonly ArmChain chain;
            readonly Transform upper;
            public readonly Transform Source;
            public bool Valid => chain.IsValid && Source;

            public Arm(Transform body, Transform arms, string side)
            {
                var from = MannyRig.Find(body, "clavicle_" + side);
                var to = MannyRig.Find(arms, "clavicle_" + side);
                chain = new ArmChain(to, side);
                if (!from || !chain.IsValid) return;
                upper = chain.Wrist.parent.parent;
                Source = new ArmChain(from, side).Wrist;
                Link(from, to);
                foreach (string finger in new[] { "index", "middle", "ring", "pinky" })
                    for (int i = 1; i <= 3; i++)
                        fingers.Add((MannyRig.Find(to, finger + "_0" + i + "_" + side), i == 1 ? 66 : i == 2 ? 87 : 52));
            }

            void Link(Transform source, Transform target)
            {
                if (!source) return;
                bones.Add((source, target));

                foreach (Transform child in target) Link(source.Find(child.name), child);
            }

            public void Sample()
            {
                foreach (var bone in bones)
                    bone.target.SetPositionAndRotation(bone.source.position, bone.source.rotation);
            }

            public void Grip(Transform eye, Vector3 origin, Vector3 pivot, Quaternion delta, float side)
            {
                var point = pivot + delta * (Source.position - origin);
                Place(eye, point, delta * Source.rotation, side);
            }

            public void Raise(Transform eye, Vector3 local, float side, float strike, float air,bool knifeGrip)
            {
                Vector3 point = eye.TransformPoint(local);
                if(knifeGrip){
                    var blade=Vector3.Lerp(new Vector3(-.34f,.49f,1),Vector3.forward,strike);
                    var ready=Quaternion.LookRotation(blade,Vector3.down);
                    Place(eye,point,eye.rotation*ready*Quaternion.Inverse(KnifeGrip.GripRotation),side);
                    return;
                }
                var axis = Vector3.Lerp(new Vector3(-side * .19f, .45f, .65f), Vector3.forward, strike);
                var palm = Vector3.Lerp(new Vector3(-side, -.35f, 0), Vector3.down, strike);
                var rotation = eye.rotation * Quaternion.LookRotation(Vector3.ProjectOnPlane(palm, axis), axis);
                Place(eye, point, rotation * (side < 0 ? ThirdPersonCombat.LeftBasis : ThirdPersonCombat.RightBasis), side);
                float curl = Mathf.Lerp(.70f, 1, strike) * (1 - .72f * air);
                foreach (var finger in fingers)
                    finger.bone.localRotation = Quaternion.Euler(finger.angle * curl, 0, 0);
            }

            public void Place(Transform eye, Vector3 point, Quaternion rotation, float side)
            {
                upper.position = eye.TransformPoint(new Vector3(side * .202f, -.21f, -.09f));
                // Protract the shoulder for the forward hand instead of detaching the wrist.
                upper.position += point - chain.ClampReach(point);
                chain.Swing(Quaternion.FromToRotation(chain.Wrist.parent.position - upper.position,
                    eye.TransformDirection(new Vector3(side * .10f, -.27f, .16f))));
                chain.Place(point, rotation);
            }
        }
    }
}
