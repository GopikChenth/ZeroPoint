using UnityEngine;
using ZeroPoint.Player;

namespace ZeroPoint.ThirdPerson
{
    // Run from PlayerAnimator.Start, after the scene references have been resolved
    // but before the first movement tick. Only one controller owns the capsule.
    public static class PlayerSetup
    {
        public static bool Activate(PlayerAnimator owner)
        {
            var prefab = Resources.Load<ThirdPersonCombat>("ZeroPointLoadout");
            var view = owner.cameraRig.GetComponent<Camera>();
            var cc = owner.GetComponent<CharacterController>();
            if (!prefab || !prefab.body || !prefab.hand || !view || !cc)
            {
                Debug.LogError("TPS setup incomplete. Run Zero_Point > Build TPS Loadout.", owner);
                return false;
            }

            var combat = Object.Instantiate(prefab, owner.transform, false);
            foreach (var target in combat.body.GetComponentsInChildren<Renderer>())
                foreach (var source in owner.model.GetComponentsInChildren<Renderer>())
                    if (source.name == target.name) target.sharedMaterials = source.sharedMaterials;

            owner.input.enabled = false;
            owner.motor.enabled = false;
            owner.cameraRig.enabled = false;
            owner.enabled = false;
            var hud = owner.GetComponent<PlayerDebugHUD>();
            if (hud) hud.enabled = false;
            owner.model.gameObject.SetActive(false);
            foreach (var arms in owner.cameraRig.GetComponentsInChildren<FirstPersonArms>(true))
            {
                arms.gameObject.SetActive(false);
                if (arms.viewCamera && arms.viewCamera != view) arms.viewCamera.enabled = false;
            }

            owner.gameObject.layer = 2;
            cc.height = 1.82f;
            cc.center = Vector3.up * .91f;
            cc.radius = .305f;
            cc.stepOffset = .29f;
            cc.skinWidth = .025f;
            cc.slopeLimit = 45f;
            cc.minMoveDistance = .001f;
            view.nearClipPlane = .03f;
            var motor = owner.gameObject.AddComponent<ThirdPersonMotor>();
            motor.body = combat.body;
            motor.combat = combat;
            motor.view = view;
            motor.airControl = owner.input.thirdPersonAirControl;
            if (owner.input.thirdPersonFootIK) combat.body.gameObject.AddComponent<ThirdPersonFootIK>();
            return true;
        }
    }
}
