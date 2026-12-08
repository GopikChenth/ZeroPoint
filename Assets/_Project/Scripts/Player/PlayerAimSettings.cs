using UnityEngine;

namespace ZeroPoint.Player
{
    public sealed class PlayerAimSettings
    {
        const string Prefix = "ZeroPoint.Aim.";
        public const float DefaultAimMultiplier = 0.65f;
        public const float DefaultCameraMotion = 0.70f;

        public float? MouseSensitivity;
        public float AimMultiplier = DefaultAimMultiplier;
        public float? FirstPersonFov;
        public float? ThirdPersonFov;
        public float CameraMotion = DefaultCameraMotion;

        public static PlayerAimSettings Load()
        {
            return new PlayerAimSettings
            {
                MouseSensitivity = Read("MouseSensitivity", 0.01f, 0.40f),
                AimMultiplier = Read("AimMultiplier", 0.10f, 1.50f) ?? DefaultAimMultiplier,
                FirstPersonFov = Read("FirstPersonFov", 60f, 120f),
                ThirdPersonFov = Read("ThirdPersonFov", 40f, 110f),
                CameraMotion = Read("CameraMotion", 0f, 1f) ?? DefaultCameraMotion
            };
        }

        public void Reset()
        {
            MouseSensitivity = null;
            AimMultiplier = DefaultAimMultiplier;
            FirstPersonFov = null;
            ThirdPersonFov = null;
            CameraMotion = DefaultCameraMotion;
        }

        public void Save()
        {
            Write("MouseSensitivity", MouseSensitivity);
            Write("AimMultiplier", AimMultiplier);
            Write("FirstPersonFov", FirstPersonFov);
            Write("ThirdPersonFov", ThirdPersonFov);
            Write("CameraMotion", CameraMotion);
            PlayerPrefs.Save();
        }

        public Vector2 MouseLookDegrees(Vector2 delta, float sceneSensitivity, bool aimed)
        {
            float sensitivity = MouseSensitivity ?? sceneSensitivity;
            return delta * (sensitivity * (aimed ? AimMultiplier : 1f));
        }

        public float BaseHorizontalFov(CameraSettings.View defaults, bool thirdPerson, float aimAmount)
        {
            float sceneHip = thirdPerson ? defaults.thirdPersonFov : defaults.firstPersonFov;
            float sceneAim = thirdPerson ? defaults.thirdPersonAimFov : defaults.firstPersonAimFov;
            float hip = (thirdPerson ? ThirdPersonFov : FirstPersonFov) ?? sceneHip;

            // Preserve the authored lens magnification when players change their hip FOV.
            float halfAngle = 0.5f * Mathf.Deg2Rad;
            float zoomRatio = Mathf.Tan(sceneAim * halfAngle) / Mathf.Tan(sceneHip * halfAngle);
            float aimed = Mathf.Atan(Mathf.Tan(hip * halfAngle) * zoomRatio) / halfAngle;
            return Mathf.Lerp(hip, aimed, aimAmount);
        }

        static float? Read(string name, float min, float max)
        {
            float value = PlayerPrefs.GetFloat(Prefix + name, float.NaN);
            return float.IsNaN(value) || float.IsInfinity(value) ? null : Mathf.Clamp(value, min, max);
        }

        static void Write(string name, float? value)
        {
            if (value.HasValue) PlayerPrefs.SetFloat(Prefix + name, value.Value);
            else PlayerPrefs.DeleteKey(Prefix + name);
        }
    }
}
