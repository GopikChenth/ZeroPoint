using UnityEngine;
using UnityEngine.Rendering;

namespace ZeroPoint.Player
{
    enum RifleAnimation
    {
        None,
        Fire,
        Reload,
        TacticalReload
    }

    /// <summary>Samples the HK416's transform clips after the base character Animator.</summary>
    sealed class RifleHoldPose
    {
        const string ResourceFolder = "HK416/";
        const string ChestPath = "Armature/root/pelvis/spine_01/spine_02/spine_03";
        static readonly Quaternion MountRotation = Quaternion.Euler(90f, 0f, 0f);

        readonly GameObject _rig;
        readonly GameObject _weapon;
        readonly Transform _mount;
        readonly Transform _muzzle, _rightGrip, _leftSupport;
        readonly ArmChain _rightArm, _leftArm;
        readonly Transform[] _arms;
        readonly Quaternion[] _baseRotations;
        readonly AnimationClip _ready, _aim, _fire, _reload, _tacticalReload;
        readonly bool _viewmodel;


        RifleHoldPose(GameObject rig, GameObject weapon, Transform mount, Transform[] arms, ArmChain rightArm,
            ArmChain leftArm, bool viewmodel,
            AnimationClip ready, AnimationClip aim, AnimationClip fire, AnimationClip reload, AnimationClip tacticalReload)
        {
            _rig = rig;
            _weapon = weapon;
            _mount = mount;
            _muzzle = weapon.transform.Find("Socket_Muzzle");
            _rightGrip = weapon.transform.Find("Socket_Grip_R");
            _leftSupport = weapon.transform.Find("Socket_Support_L");
            _rightArm = rightArm;
            _leftArm = leftArm;
            _arms = arms;
            _baseRotations = new Quaternion[arms.Length];
            _viewmodel = viewmodel;
            _ready = ready;
            _aim = aim;
            _fire = fire;
            _reload = reload;
            _tacticalReload = tacticalReload;
        }

        public static RifleHoldPose CreateViewmodel(Transform rig) => Create(rig, true);
        public static RifleHoldPose CreateWorldModel(Transform rig) => Create(rig, false);

        static RifleHoldPose Create(Transform rig, bool viewmodel)
        {
            var chest = rig.Find(ChestPath);
            var left = chest ? chest.Find("clavicle_l") : null;
            var right = chest ? chest.Find("clavicle_r") : null;
            var leftArm = new ArmChain(left, "l");
            var rightArm = new ArmChain(right, "r");
            var model = Resources.Load<GameObject>(ResourceFolder + "Rifle_HK416");
            var ready = Resources.Load<AnimationClip>(ResourceFolder + "Anim_Ready_HK416");
            var aim = Resources.Load<AnimationClip>(ResourceFolder + "Anim_Aim_HK416");
            var fire = Resources.Load<AnimationClip>(ResourceFolder + "Anim_Fire_HK416");
            var reload = Resources.Load<AnimationClip>(ResourceFolder + "Anim_Reload_HK416_Normal");
            var tactical = Resources.Load<AnimationClip>(ResourceFolder + "Anim_Reload_HK416_Tactical");
            if (!leftArm.IsValid || !rightArm.IsValid || !model || !ready || !aim || !fire || !reload || !tactical
                || !model.transform.Find("Socket_Muzzle") || !model.transform.Find("Socket_Grip_R")
                || !model.transform.Find("Socket_Support_L"))
            {
                Debug.LogWarning("The HK416 requires both arm chains, the socketed prefab, and five animation clips.", rig);
                return null;
            }

            var leftBones = left.GetComponentsInChildren<Transform>(true);
            var rightBones = right.GetComponentsInChildren<Transform>(true);
            var arms = new Transform[leftBones.Length + rightBones.Length];
            leftBones.CopyTo(arms, 0);
            rightBones.CopyTo(arms, leftBones.Length);

            var mount = new GameObject("HK416_Anchor").transform;
            mount.SetParent(rightArm.Wrist, false);
            var weapon = Object.Instantiate(model, mount, false);
            weapon.name = "Rifle_HK416";
            foreach (var renderer in weapon.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = rig.gameObject.layer;
                if (viewmodel) renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            weapon.SetActive(false);
            return new RifleHoldPose(rig.gameObject, weapon, mount, arms, rightArm, leftArm, viewmodel,
                ready, aim, fire, reload, tactical);
        }

        public void SetVisible(bool visible)
        {
            if (_weapon && _weapon.activeSelf != visible)
            {
                _weapon.SetActive(visible);
            }
        }

        public void Apply(PlayerInputReader input, PlayerCameraRig cameraRig)
        {
            // Restore the animated mount before solving this frame's aim.
            _weapon.transform.SetLocalPositionAndRotation(Vector3.zero, MountRotation);
            SamplePose(input, cameraRig.AimAmount);
            // The overlay is already camera-relative. A world ray hit can jump
            // metres between frames at a corner, dragging the whole pose with it.
            if (_viewmodel) return;
            Vector3 point = cameraRig.CrosshairTarget(out Ray ray);
            AlignBarrel(ray, point);
        }

        void SamplePose(PlayerInputReader input, float aim)
        {
            // The aim clip is a pitch sweep, not a ready-to-aim transition.
            // Blend the actual poses using the same weight as the camera zoom.
            if (aim < 0.999f) _ready.SampleAnimation(_rig, 0f);
            if (aim > 0.001f)
            {
                float pitch = _viewmodel ? 0.5f : Mathf.InverseLerp(70f, -60f, input.Pitch);
                BlendClip(_aim, _aim.length * pitch, aim >= 0.999f ? 1f : aim);
            }

            var action = input.WeaponAnimation switch
            {
                RifleAnimation.Fire => _fire,
                RifleAnimation.Reload => _reload,
                RifleAnimation.TacticalReload => _tacticalReload,
                _ => null
            };
            float elapsed = Time.time - input.WeaponAnimationStart;
            if (!action || elapsed >= action.length)
                return;

            float enter = input.WeaponAnimation == RifleAnimation.Fire ? 0.025f : 0.12f;
            float blend = Mathf.Min(elapsed / enter, (action.length - elapsed) / 0.12f);
            BlendClip(action, elapsed, blend);
        }

        void BlendClip(AnimationClip action, float elapsed, float blend)
        {
            if (blend >= 1f)
            {
                action.SampleAnimation(_rig, elapsed);
                return;
            }

            for (int i = 0; i < _arms.Length; i++)
                _baseRotations[i] = _arms[i].localRotation;
            Vector3 mountPosition = _mount.localPosition;
            Quaternion mountRotation = _mount.localRotation;
            action.SampleAnimation(_rig, elapsed);
            for (int i = 0; i < _arms.Length; i++)
                _arms[i].localRotation = Quaternion.Slerp(_baseRotations[i], _arms[i].localRotation, blend);
            _mount.SetLocalPositionAndRotation(
                Vector3.Lerp(mountPosition, _mount.localPosition, blend),
                Quaternion.Slerp(mountRotation, _mount.localRotation, blend));
        }

        void AlignBarrel(Ray ray, Vector3 target)
        {
            var weapon = _weapon.transform;
            Vector3 grip = _rightGrip.position;
            Quaternion originalRotation = weapon.rotation;
            Vector3 muzzleOffset = Quaternion.Inverse(originalRotation) * (_muzzle.position - grip);
            float lateralSquared = muzzleOffset.x * muzzleOffset.x + muzzleOffset.y * muzzleOffset.y;

            // Retract at close walls. If the hit is still behind the barrel, converge a little
            // farther along the same screen ray to keep the weapon facing out of the camera.
            float clearance = Mathf.Max(0f, muzzleOffset.z) + 0.08f;
            float minimumDepth = Mathf.Sqrt(lateralSquared + clearance * clearance);
            float depth = Vector3.Dot(target - grip, ray.direction);
            float pullback = Mathf.Clamp(minimumDepth - depth, 0f, 0.25f);
            Vector3 pivot = grip - ray.direction * pullback;
            target += ray.direction * Mathf.Max(0f, minimumDepth - depth - pullback);
            Vector3 direction = target - pivot;

            // Aim from the translated muzzle, including the height of the barrel above the grip.
            float forward = Mathf.Sqrt(direction.sqrMagnitude - lateralSquared);
            Vector3 targetInBoreSpace = new Vector3(muzzleOffset.x, muzzleOffset.y, forward);
            Vector3 up = Vector3.ProjectOnPlane(weapon.up, direction);
            if (up.sqrMagnitude < 0.0001f)
                up = Vector3.Cross(direction, weapon.right);
            Quaternion rotation = Quaternion.LookRotation(direction, up) *
                Quaternion.FromToRotation(targetInBoreSpace, Vector3.forward);
            Quaternion delta = rotation * Quaternion.Inverse(originalRotation);
            Vector3 weaponPosition = pivot + delta * (weapon.position - grip);

            var support = _leftArm.Wrist;
            float contact = Mathf.InverseLerp(0.24f, 0.12f, Vector3.Distance(support.position, _leftSupport.position));
            var wrist = _rightArm.Wrist;
            _rightArm.Place(pivot + delta * (wrist.position - grip), delta * wrist.rotation);
            if (contact > 0f)
            {
                // Preserve the free hand's motion once it leaves the handguard to reload.
                Vector3 position = Vector3.Lerp(support.position, pivot + delta * (support.position - grip), contact);
                Quaternion pose = Quaternion.Slerp(support.rotation, delta * support.rotation, contact);
                _leftArm.Place(position, pose);
            }
            weapon.SetPositionAndRotation(weaponPosition, rotation);
        }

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
                _upper = clavicle ? clavicle.Find("upperarm_" + side) : null;
                _elbow = _upper ? _upper.Find("lowerarm_" + side) : null;
                Wrist = _elbow ? _elbow.Find("hand_" + side) : null;
            }

            public void Place(Vector3 target, Quaternion rotation)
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
}
