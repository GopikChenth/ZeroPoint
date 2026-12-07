using System;
using UnityEngine;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Every camera value in one asset: Assets/_Project/Settings/CameraSettings.asset.
    /// Select it in the Project window and tweak it in the Inspector; changes apply live in Play mode.
    /// Make a copy (Ctrl+D) to try a different feel and drop it into the camera's Settings slot.
    /// </summary>
    [CreateAssetMenu(fileName = "CameraSettings", menuName = "Zero_Point/Camera Settings")]
    public class CameraSettings : ScriptableObject
    {
        [Serializable]
        public class View
        {
            [Tooltip("First-person horizontal FOV (degrees), like a shooter's settings menu.")]
            [Range(60f, 120f)] public float firstPersonFov = 100f;
            [Tooltip("Third-person horizontal FOV. Narrower = character bigger in frame, less stretched (more cinematic).")]
            [Range(40f, 110f)] public float thirdPersonFov = 70f;
            [Tooltip("First-person FOV while aiming (right mouse / left trigger).")]
            [Range(30f, 110f)] public float firstPersonAimFov = 80f;
            [Tooltip("Third-person FOV while aiming.")]
            [Range(30f, 110f)] public float thirdPersonAimFov = 55f;
            [Tooltip("How fast the view zooms in and out when aiming (higher = snappier).")]
            public float aimZoomSpeed = 12f;
            [Tooltip("Extra FOV at high speed (sprint, slide, bhop).")]
            public float speedFovBoost = 6f;
            public float fovSmoothing = 8f;
        }

        [Serializable]
        public class ThirdPersonFraming
        {
            [Tooltip("Camera offset from the eyes: x = right, y = up, z = back (negative).")]
            public Vector3 shoulderOffset = new Vector3(0.6f, 0.3f, -1.95f);
            [Tooltip("Offset while aiming: tighter on the shoulder.")]
            public Vector3 aimShoulderOffset = new Vector3(0.5f, 0.18f, -1.2f);
            [Tooltip("Seconds the camera takes to catch up sideways/forwards. 0 = locked to the character.")]
            [Range(0f, 0.4f)] public float followLagHorizontal = 0.07f;
            [Tooltip("Seconds the camera takes to catch up vertically (jumps, crouch, stairs). Slightly more than horizontal feels softer.")]
            [Range(0f, 0.4f)] public float followLagVertical = 0.12f;
            [Tooltip("The lag never lets the character get further than this from the ideal spot (metres), so fast bhops can't lose it.")]
            public float maxLagDistance = 0.6f;
            [Tooltip("During a vault, mantle, hang or climb, follow the character's real head instead of the motor's eye point " +
                     "(which rides over the obstacle while the body is tucked below it).")]
            public bool traversalFollowsBody = true;
            [Tooltip("How fast the camera switches to and from following the body (1 / seconds).")]
            public float traversalBlendSpeed = 8f;
            [Tooltip("Height above the head bone the camera orbits while following the body (metres).")]
            public float traversalHeadOffset = 0.05f;
        }

        [Serializable]
        public class Collision
        {
            public float radius = 0.2f;
            public LayerMask mask = Physics.DefaultRaycastLayers;
            [Tooltip("How fast the camera moves in when a wall is in the way (high, so it never clips).")]
            public float pullInSpeed = 30f;
            [Tooltip("How fast it eases back out once the wall is gone (low = smooth).")]
            public float easeOutSpeed = 4f;
        }

        [Serializable]
        public class Tilt
        {
            [Tooltip("Roll (degrees) when strafing.")]
            public float strafeTilt = 1.2f;
            [Tooltip("Roll (degrees) while sliding.")]
            public float slideTilt = 4f;
            public float tiltSmoothing = 10f;
            [Tooltip("Third person uses this fraction of the tilt.")]
            [Range(0f, 1f)] public float thirdPersonTiltScale = 0.3f;
        }

        [Serializable]
        public class Dip
        {
            [Tooltip("How far the view dips on landing per m/s of fall speed.")]
            public float landingDipStrength = 0.35f;
            public float maxLandingDip = 0.25f;
            [Tooltip("Dip kick when a vault, mantle or ledge grab starts.")]
            public float traversalDip = 1.2f;
            public float dipStiffness = 120f;
            public float dipDamping = 16f;
        }

        [Serializable]
        public class Sway
        {
            [Tooltip("Slow breathing drift of the view while standing (degrees).")]
            public float idleSwayAngle = 0.25f;
            [Tooltip("Breaths per second.")]
            public float idleSwayFrequency = 0.22f;
            [Tooltip("Up-down camera bob while moving on the ground (metres at running speed).")]
            public float moveBobHeight = 0.02f;
            [Tooltip("Bobs per second for each m/s of speed (roughly one bob per footstep).")]
            public float moveBobFrequencyPerMps = 0.5f;
            [Tooltip("Third person uses this fraction of the sway and bob.")]
            [Range(0f, 2f)] public float thirdPersonScale = 1f;
        }

        [Serializable]
        public class Shake
        {
            [Tooltip("Strongest shake rotation (degrees) at full trauma.")]
            public float maxAngle = 2.5f;
            [Tooltip("Strongest shake movement (metres) at full trauma.")]
            public float maxOffset = 0.05f;
            [Tooltip("Shake speed (noise frequency).")]
            public float frequency = 18f;
            [Tooltip("Trauma lost per second (shake fades out).")]
            public float traumaDecay = 1.6f;
            [Tooltip("Trauma added per 10 m/s of landing speed.")]
            public float landingShake = 0.35f;
            [Tooltip("Trauma added when a vault, mantle or ledge grab starts.")]
            public float traversalShake = 0.22f;
            [Tooltip("Trauma added when a slide starts.")]
            public float slideShake = 0.15f;
            [Tooltip("Constant low shake while sprinting.")]
            public float sprintShake = 0.05f;
            [Tooltip("Constant shake during a tactical sprint.")]
            public float tacticalSprintShake = 0.1f;
            [Tooltip("Third person uses this fraction of the shake.")]
            [Range(0f, 2f)] public float thirdPersonScale = 0.8f;
        }

        [Serializable]
        public class Recoil
        {
            [Tooltip("How fast a recoil kick springs back (higher = shorter kick).")]
            public float returnSpeed = 12f;
            [Tooltip("Spring damping (1 = no bounce).")]
            [Range(0.2f, 1.5f)] public float damping = 0.75f;
        }

        public View view = new View();
        public ThirdPersonFraming thirdPerson = new ThirdPersonFraming();
        public Collision collision = new Collision();
        public Tilt tilt = new Tilt();
        public Dip dip = new Dip();
        public Sway sway = new Sway();
        public Shake shake = new Shake();
        public Recoil recoil = new Recoil();
    }
}
