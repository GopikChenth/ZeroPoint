using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    internal readonly struct ArmChain
    {
        readonly Transform _upper, _elbow;
        public Transform Wrist { get; }
        public bool IsValid => _upper && _elbow && Wrist;

        // Swing the entire animated chain around its shoulder, preserving
        // the elbow bend and the wrist's orientation relative to the forearm.
        public void Swing(Quaternion delta)
        {
            _upper.rotation = delta * _upper.rotation;
        }

        public Vector3 ClampReach(Vector3 target)
        {
            float reach = Vector3.Distance(_upper.position, _elbow.position)
                        + Vector3.Distance(_elbow.position, Wrist.position);
            return _upper.position + Vector3.ClampMagnitude(target - _upper.position, reach - .002f);
        }

        public ArmChain(Transform clavicle, string side)
        {
            _upper = clavicle ? MannyRig.Find(clavicle, "upperarm_" + side) : null;
            _elbow = _upper ? MannyRig.Find(_upper, "lowerarm_" + side) : null;
            Wrist = _elbow ? MannyRig.Find(_elbow, "hand_" + side) : null;
        }

        public void Place(Vector3 target, Quaternion rotation, Vector3 bendHint = default, float hintWeight = 0)
        {
            Vector3 start = _upper.position;
            Vector3 upper = _elbow.position - start;
            Vector3 lower = Wrist.position - _elbow.position;
            Vector3 reach = target - start;
            float length = reach.magnitude;
            if (length < 0.0001f)
                return;
            Vector3 direction = reach / length;
            length = Mathf.Clamp(length, Mathf.Abs(upper.magnitude - lower.magnitude) + 0.0001f,
                upper.magnitude + lower.magnitude - 0.0001f);
            Vector3 pole = Vector3.ProjectOnPlane(upper, direction);
            if (pole.sqrMagnitude < 0.000001f)
                pole = Vector3.ProjectOnPlane(_upper.up, direction);
            if (hintWeight > 0)
            {
                var hint = Vector3.ProjectOnPlane(bendHint,direction);
                if (hint.sqrMagnitude > .0001f)
                    pole = Vector3.Slerp(pole.normalized,hint.normalized,hintWeight);
            }
            float along = (upper.sqrMagnitude - lower.sqrMagnitude + length * length) / (2f * length);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper.sqrMagnitude - along * along));
            Vector3 elbow = start + direction * along + pole.normalized * height;
            Vector3 wrist = start + direction * length;
            _upper.rotation = Quaternion.FromToRotation(upper, elbow - start) * _upper.rotation;
            _elbow.rotation = Quaternion.FromToRotation(Wrist.position - _elbow.position, wrist - _elbow.position)
                * _elbow.rotation;
            Wrist.rotation = rotation;
        }
    }
}
