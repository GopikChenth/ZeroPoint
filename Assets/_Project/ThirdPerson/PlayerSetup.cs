using UnityEngine;
using ZeroPoint.Player;

namespace ZeroPoint.ThirdPerson
{
    // Run from PlayerAnimator.Start, after the scene references have been resolved
    // but before the first movement tick. Only one controller owns the capsule.
    public static class PlayerSetup
    {
        public static bool Activate(PlayerAnimator owner, ThirdPersonControlMode mode = ThirdPersonControlMode.Local, uint playerId = 0)
        {
            var prefab = Resources.Load<ThirdPersonCombat>("ZeroPointLoadout");
            var view = owner.cameraRig ? owner.cameraRig.GetComponent<Camera>() : null;
            var cc = owner.GetComponent<CharacterController>();
            bool local = mode == ThirdPersonControlMode.Local;
            if (!prefab || !prefab.body || !prefab.hand || (local && !view) || !cc)
            {
                Debug.LogError("TPS setup incomplete. Run Zero_Point > Build TPS Loadout.", owner);
                return false;
            }

            var combat = Object.Instantiate(prefab, owner.transform, false);
            combat.isLocalPlayer = local;
            combat.ownerId = playerId;
            combat.ownerRoot = owner.transform;
            combat.authoritativeDamage = mode != ThirdPersonControlMode.RemoteProxy;
            foreach (var target in combat.body.GetComponentsInChildren<Renderer>())
                foreach (var source in owner.model.GetComponentsInChildren<Renderer>())
                    if (source.name == target.name) target.sharedMaterials = source.sharedMaterials;

            owner.input.enabled = false;
            owner.motor.enabled = false;
            if (owner.cameraRig) owner.cameraRig.enabled = false;
            owner.enabled = false;
            var hud = owner.GetComponent<PlayerDebugHUD>();
            if (hud) hud.enabled = false;
            owner.model.gameObject.SetActive(false);
            if (owner.cameraRig)
            {
                foreach (var arms in owner.cameraRig.GetComponentsInChildren<FirstPersonArms>(true))
                {
                    arms.gameObject.SetActive(false);
                    if (arms.viewCamera && arms.viewCamera != view) arms.viewCamera.enabled = false;
                }
                if (!local)
                {
                    if (view) view.enabled = false;
                    var listener = owner.cameraRig.GetComponent<AudioListener>();
                    if (listener) listener.enabled = false;
                }
            }

            owner.gameObject.layer = local ? 2 : 0;
            cc.height = 1.82f;
            cc.center = Vector3.up * .91f;
            cc.radius = .305f;
            cc.stepOffset = .29f;
            cc.skinWidth = .025f;
            cc.slopeLimit = 45f;
            cc.minMoveDistance = .001f;
            if (local && view) view.nearClipPlane = .03f;
            var motor = owner.gameObject.AddComponent<ThirdPersonMotor>();
            motor.controlMode = mode;
            motor.playerId = playerId;
            motor.captureCursor = local;
            motor.body = combat.body;
            motor.combat = combat;
            motor.view = local ? view : null;
            motor.airControl = owner.input.thirdPersonAirControl;
            var profile = Resources.Load<ThirdPersonMovementProfile>("MW3MovementProfile");
            if (profile)
            {
                motor.movementProfile = profile;
                profile.ApplyTo(motor);
            }
            if (owner.input.thirdPersonFootIK) combat.body.gameObject.AddComponent<ThirdPersonFootIK>();
            return true;
        }
    }
}
