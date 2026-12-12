using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ZeroPoint.Player
{
    /// <summary>Fits both arm chains to the M4 after the character Animator evaluates.</summary>
    sealed class SecondaryHoldPose
    {
        readonly Transform _weaponRoot;
        readonly Vector3 _heldPosition;
        readonly ArmGrip _right;
        readonly ArmGrip _left;
        readonly bool _viewmodel;

        SecondaryHoldPose(Transform weaponRoot, Vector3 heldPosition, ArmGrip right, ArmGrip left, bool viewmodel)
        {
            _weaponRoot = weaponRoot;
            _heldPosition = heldPosition;
            _right = right;
            _left = left;
            _viewmodel = viewmodel;
        }

        public static SecondaryHoldPose CreateViewmodel(Transform arms, Vector3 eye)
            => Create(arms, eye + new Vector3(0.13f, -0.19f, 0.245f), true);

        public static SecondaryHoldPose CreateWorldModel(Transform character)
            => Create(character, new Vector3(0.10f, -0.19f, 0.25f), false);

        static SecondaryHoldPose Create(Transform arms, Vector3 heldPosition, bool viewmodel)
        {
            // Pick the bones before instantiating the weapon so only the arm rig is searched.
            var bones = arms.GetComponentsInChildren<Transform>(true);
            var right = new ArmGrip(bones, "r");
            var left = new ArmGrip(bones, "l");
            var modelAsset = Resources.Load<GameObject>("M4_Carbine");
            if (!right.IsValid || !left.IsValid || !modelAsset)
            {
                Debug.LogWarning("The M4 hold pose needs the character arm bones and the M4_Carbine model.", arms);
                return null;
            }

            var weaponRoot = new GameObject(viewmodel ? "M4 Viewmodel" : "M4 World Model").transform;
            weaponRoot.SetParent(arms, false);
            // Angle the world carry outward slightly so it reads from the shoulder camera.
            if (!viewmodel) weaponRoot.localRotation = Quaternion.Euler(4f, 12f, 0f);
            weaponRoot.gameObject.layer = arms.gameObject.layer;
            weaponRoot.gameObject.SetActive(false);
            var model = Object.Instantiate(modelAsset, weaponRoot, false).transform;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;

            if (!TryMeshCenter(model, "Grip", out Vector3 grip)
                || !TryMeshCenter(model, "Trigger", out Vector3 trigger)
                || !TryMeshCenter(model, "Front_Barrel", out Vector3 front)
                || !TryMeshCenter(model, "Flash_Muzzle", out Vector3 muzzle)
                || !TryMeshCenter(model, "Firing_Barrel", out Vector3 barrel)
                || !TryMeshCenter(model, "Scope_Track", out Vector3 rail)
                || !TryMeshCenter(model, "Butt_Stock", out Vector3 stock)
                || (muzzle - stock).sqrMagnitude < 0.000001f)
            {
                Object.Destroy(weaponRoot.gameObject);
                Debug.LogWarning("The imported M4 is missing the mesh landmarks for its held pose.", arms);
                return null;
            }

            // Put the gun's barrel on local +Z and center the mount on its grip.
            Quaternion modelRotation = Quaternion.Inverse(Quaternion.LookRotation(muzzle - barrel, rail - grip));
            float scale = 0.62f / Vector3.Distance(muzzle, stock);
            model.localRotation = modelRotation;
            model.localScale = Vector3.one * scale;
            model.localPosition = -(modelRotation * (grip * scale));

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = arms.gameObject.layer;
                if (viewmodel) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            Vector3 triggerPoint = model.localPosition + modelRotation * (trigger * scale);
            Vector3 supportPoint = model.localPosition + modelRotation * (front * scale);
            right.Attach(weaponRoot, "Right Grip", triggerPoint + new Vector3(0.081f, -0.15f, -0.066f),
                new Vector3(-0.52f, 0.65f, 0.55f), new Vector3(0f, 1f, 0.4f), new Vector3(0.75f, -1f, -0.2f));
            left.Attach(weaponRoot, "Left Support", supportPoint + new Vector3(-0.080f, -0.105f, -0.207f),
                new Vector3(0.35f, 0.30f, 0.88f), new Vector3(0f, 0.9f, 0.4f), new Vector3(-0.75f, -1f, -0.2f));

            return new SecondaryHoldPose(weaponRoot, heldPosition, right, left, viewmodel);
        }

        public void SetVisible(bool visible)
        {
            if (_weaponRoot && _weaponRoot.gameObject.activeSelf != visible)
                _weaponRoot.gameObject.SetActive(visible);
        }

        public void Apply(float time)
        {
            // The world model follows the animated shoulders so crouching and locomotion carry the rifle along.
            Vector3 shoulders = _viewmodel ? Vector3.zero : _weaponRoot.parent.InverseTransformPoint((_right.Shoulder + _left.Shoulder) * 0.5f);
            _weaponRoot.localPosition = shoulders + _heldPosition + Vector3.up * (0.0025f * Mathf.Sin(time * Mathf.PI));
            _right.Solve();
            _left.Solve();
        }

        static bool TryMeshCenter(Transform model, string name, out Vector3 center)
        {
            var part = model.Find(name);
            if (part && part.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
            {
                center = model.InverseTransformPoint(part.TransformPoint(filter.sharedMesh.bounds.center));
                return true;
            }

            center = Vector3.zero;
            return false;
        }

        sealed class ArmGrip
        {
            readonly Transform _upper, _forearm, _hand, _middle, _index, _pinky;
            Transform _target;
            Quaternion _handOffset;
            Vector3 _elbowDirection;

            public ArmGrip(Transform[] bones, string side)
            {
                Transform Find(string bone) => Array.Find(bones, item => item.name == $"{bone}_{side}");
                _upper = Find("upperarm");
                _forearm = Find("lowerarm");
                _hand = Find("hand");
                _middle = Find("middle_01");
                _index = Find("index_01");
                _pinky = Find("pinky_01");
            }

            public bool IsValid => _upper && _forearm && _hand && _middle && _index && _pinky;
            public Vector3 Shoulder => _upper.position;

            public void Attach(Transform weapon, string name, Vector3 position, Vector3 fingers, Vector3 thumb, Vector3 elbow)
            {
                Quaternion currentPalm = Quaternion.LookRotation(_middle.position - _hand.position, _index.position - _pinky.position);
                _handOffset = Quaternion.Inverse(currentPalm) * _hand.rotation;
                _target = new GameObject(name).transform;
                _target.SetParent(weapon, false);
                _target.SetLocalPositionAndRotation(position, Quaternion.LookRotation(fingers, thumb));
                _elbowDirection = elbow;
            }

            public void Solve()
            {
                Vector3 shoulder = _upper.position;
                Vector3 reach = _target.position - shoulder;
                float reachLength = reach.magnitude;
                if (reachLength < 0.0001f) return;
                Vector3 axis = reach / reachLength;
                float upperLength = Vector3.Distance(shoulder, _forearm.position);
                float forearmLength = Vector3.Distance(_forearm.position, _hand.position);
                float distance = Mathf.Clamp(reachLength, Mathf.Abs(upperLength - forearmLength) + 0.0001f,
                    upperLength + forearmLength - 0.0001f);
                Vector3 pole = Vector3.ProjectOnPlane(_target.parent.TransformDirection(_elbowDirection), axis).normalized;

                // Intersect the reach spheres of the upper arm and forearm to place the elbow.
                float along = (upperLength * upperLength - forearmLength * forearmLength + distance * distance) / (2f * distance);
                float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 elbow = shoulder + axis * along + pole * height;
                Vector3 wrist = shoulder + axis * distance;

                _upper.rotation = Quaternion.FromToRotation(_forearm.position - shoulder, elbow - shoulder) * _upper.rotation;
                _forearm.rotation = Quaternion.FromToRotation(_hand.position - _forearm.position, wrist - _forearm.position) * _forearm.rotation;
                _hand.rotation = _target.rotation * _handOffset;
            }
        }
    }
}
