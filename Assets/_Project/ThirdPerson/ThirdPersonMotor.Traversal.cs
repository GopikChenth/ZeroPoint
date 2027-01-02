using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    public sealed partial class ThirdPersonMotor
    {
        sealed class LedgeHand
        {
            readonly ArmChain arm;
            readonly Transform index, pinky, middle;
            readonly float side;
            public Vector3 Target;
            public float Weight;

            public LedgeHand(Transform rig, string suffix, float side)
            {
                this.side = side;
                arm = new ArmChain(MannyRig.Find(rig,"clavicle_"+suffix),suffix);
                index = MannyRig.Find(arm.Wrist,"index_01_"+suffix);
                middle = MannyRig.Find(arm.Wrist,"middle_01_"+suffix);
                pinky = MannyRig.Find(arm.Wrist,"pinky_01_"+suffix);
            }

            public Vector3 ReachCorrection => Target - arm.ClampReach(Target);

            public void Plant(Vector3 inward, Vector3 across)
            {
                if (Weight <= 0) return;
                var wrist = arm.Wrist;
                // Use the knuckles to align the actual palm, independent of the
                // different left and right wrist axes on the native COD rig.
                Vector3 fingers = middle.position-wrist.position;
                Vector3 back = Vector3.Cross(fingers,(pinky.position-index.position)*side);
                var palm = Quaternion.LookRotation(fingers,back);
                var flat = Quaternion.LookRotation(inward,Vector3.up)*Quaternion.Inverse(palm)*wrist.rotation;
                var target = Vector3.Lerp(wrist.position,Target,Weight);
                var rotation = Quaternion.Slerp(wrist.rotation,flat,Weight);
                arm.Place(target,rotation,across*side*.65f - Vector3.up - inward*.55f,Weight);
            }
        }

        LedgeHand ledgeLeft, ledgeRight;
        Transform traversalHips;

        // The capsule path clears the obstacle. Independently fit the animated
        // shoulders to the lip before solving the elbows, without stretching bones.
        void FitTraversalPose()
        {
            if (!Traversing || !body || travel.sqrMagnitude < .5f) return;
            if (!traversalHips || !traversalHips.IsChildOf(body.transform))
            {
                traversalHips = MannyRig.Find(body.transform,"pelvis");
                ledgeLeft = new LedgeHand(body.transform,"l",-1);
                ledgeRight = new LedgeHand(body.transform,"r",1);
            }
            Vector3 inward = travel.normalized;
            Vector3 across = Vector3.Cross(Vector3.up,inward);
            float t = duration > 0 ? Mathf.Clamp01(elapsed/duration) : 0;
            float Ramp(float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
            bool vault = moveSpecial=="Vault";
            bool mantle = moveSpecial=="Mantle";
            bool grab = moveSpecial=="Grab";
            bool climb = moveSpecial=="Climb";
            float pin = vault ? Ramp(.10f,.30f)*(1-Ramp(.57f,.77f)) :
                mantle ? Ramp(.04f,.23f)*(1-Ramp(.56f,.78f)) :
                grab ? Ramp(.12f,.65f) : climb ? 1-Ramp(.38f,.65f) : 1;
            if (pin <= 0) return;

            // The weapon hand stays free on a one-handed vault or pistol mantle.
            float right = vault || (mantle && combat && combat.Body!="Unarmed") ? 0 :
                moveSpecial=="Hang" ? 1-Mathf.SmoothStep(0,1,drawTime/.12f) : 1;
            var edge = ledgeLip + Vector3.up*.034f - inward*.032f;
            float width = vault ? .30f : .195f;
            ledgeLeft.Target = edge - across*width;
            ledgeRight.Target = edge + across*width;
            ledgeLeft.Weight = pin;
            ledgeRight.Weight = pin*right;
            if (grab)
            {
                // Reach above the edge before the palms drop onto it.
                float lift = .115f*Mathf.Sin(Mathf.PI*pin);
                ledgeLeft.Target += Vector3.up*lift;
                ledgeRight.Target += Vector3.up*lift;
            }
            // Project both reach constraints onto the pelvis. Work on the
            // animated skeleton only, leaving the networked capsule unchanged.
            var origin = traversalHips.position;
            for (int i=0; i<3; i++)
            {
                traversalHips.position += ledgeLeft.ReachCorrection;
                if (right>0) traversalHips.position += right*ledgeRight.ReachCorrection;
            }
            traversalHips.position = Vector3.Lerp(origin,traversalHips.position,pin);
            ledgeLeft.Plant(inward,across);
            ledgeRight.Plant(inward,across);
        }
    }
}
