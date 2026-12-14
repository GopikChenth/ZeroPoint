using UnityEngine;
using UnityEngine.InputSystem;

namespace ZeroPoint.Player
{
    /// <summary>
    /// Temporary on-screen readout for tuning movement: speed, state, FPS and a crosshair.
    /// F1 toggles auto-bhop, F2 toggles help, F3 samples horizontal travel speed.
    /// </summary>
    public class PlayerDebugHUD : MonoBehaviour
    {
        public PlayerMotor motor;
        public bool showHelp = true;

        float _peakSpeed, _fps, _fpsTimer;
        int _frames;
        GUIStyle _style;

        const double SpeedSampleSeconds = 0.5;
        PlayerInputReader _input;
        double _sampleStartTime;
        Vector3 _sampleStartPosition;
        string _sampleMode, _sampleResult;

        void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (motor) _input = motor.GetComponent<PlayerInputReader>();
        }

        void Update()
        {
            if (!motor) return;

            var kb = Keyboard.current;
            if (kb != null && !(_input && _input.SettingsOpen))
            {
                if (kb.f1Key.wasPressedThisFrame) motor.settings.autoBhop = !motor.settings.autoBhop;
                if (kb.f2Key.wasPressedThisFrame) showHelp = !showHelp;
                if (kb.rKey.wasPressedThisFrame) _peakSpeed = 0f;
            }

            _peakSpeed = Mathf.Max(_peakSpeed, motor.HorizontalSpeed);

            _frames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _fps = _frames / _fpsTimer;
                _frames = 0;
                _fpsTimer = 0f;
            }
        }

        void LateUpdate()
        {
            if (!motor) return;

            if (_input && (_input.ResetPressedThisFrame || _input.SettingsOpen))
            {
                _sampleMode = null;
                _sampleResult = null;
                return;
            }

            string mode = GetSpeedSampleMode();
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                _sampleMode = mode;
                _sampleStartTime = Time.timeAsDouble;
                _sampleStartPosition = motor.InterpolatedPosition;
                _sampleResult = mode == null ? "Start moving on the ground first." : $"Measuring {mode}…";
                return;
            }

            if (_sampleMode == null) return;
            if (_sampleMode != mode)
            {
                _sampleMode = null;
                _sampleResult = "Movement changed. Press F3 during a steady run.";
                return;
            }

            double elapsed = Time.timeAsDouble - _sampleStartTime;
            if (elapsed < SpeedSampleSeconds) return;

            // Use travel of the player capsule, including root motion and collision response.
            Vector3 travel = motor.InterpolatedPosition - _sampleStartPosition;
            float distance = new Vector2(travel.x, travel.z).magnitude;
            _sampleResult = $"{_sampleMode}  {distance / elapsed:0.00} m/s";
            _sampleMode = null;
        }

        string GetSpeedSampleMode()
        {
            if (!motor.IsGrounded || motor.IsTraversing || motor.HorizontalSpeed < 0.1f) return null;
            if (motor.IsSliding) return "Slide";
            if (motor.IsTacticalSprinting) return "Tactical sprint";
            if (motor.IsSprinting) return "Sprint";
            if (motor.IsCrouching) return "Crouch movement";
            return _input && _input.AimHeld ? "Aimed movement" : "Movement";
        }

        static string Bar(float t)
        {
            int n = Mathf.RoundToInt(Mathf.Clamp01(t) * 10f);
            return "[" + new string('|', n) + new string('.', 10 - n) + "]";
        }

        void OnGUI()
        {
            if (!motor || (_input && _input.SettingsOpen)) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };
                _style.normal.textColor = Color.white;
            }

            // Crosshair dot
            const float dot = 4f;
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - dot * 0.5f, Screen.height * 0.5f - dot * 0.5f, dot, dot), Texture2D.whiteTexture);

            if (motor.IsHanging)
            {
                string prompt = motor.ClimbBlocked
                    ? "Climb blocked · Jump to retry"
                    : "Jump again to climb";
                Vector2 size = _style.CalcSize(new GUIContent(prompt));
                GUI.Box(new Rect((Screen.width - size.x) * 0.5f - 12f, Screen.height * 0.68f - 4f,
                    size.x + 24f, size.y + 8f), GUIContent.none);
                GUI.Label(new Rect((Screen.width - size.x) * 0.5f, Screen.height * 0.68f,
                    size.x + 1f, size.y), prompt, _style);
            }

            float speed = motor.HorizontalSpeed;
            string text =
                $"<b>Speed</b>  {speed:0.00} m/s\n" +
                $"<b>Peak</b>   {_peakSpeed:0.00} m/s\n" +
                $"<b>State</b>  {motor.State}{(motor.IsCrouching ? " + Crouch" : "")}{(motor.IsSprinting ? " + Sprint" : "")}\n" +
                $"<b>Auto-bhop</b> {(motor.settings.autoBhop ? "ON" : "off")}   <b>Tick</b> {motor.settings.tickRate} Hz   <b>FPS</b> {_fps:0}\n" +
                $"<b>Tac sprint</b> {(motor.IsTacticalSprinting ? "<color=#ffd84a>ACTIVE</color>" : motor.TacticalSprintCharge >= 0.999f ? "ready" : "recharging")} {Bar(motor.TacticalSprintCharge)}" +
                (motor.IsTraversing ? $"   <b>{motor.Traversal}</b>" : "");

            if (_input)
            {
                text += $"\n<b>Slot</b>  {(int)_input.SelectedSlot}  {_input.SelectedSlot}";
                if (_input.SelectedSlot == EquipmentSlot.Secondary)
                    text += _input.Secondary == SecondaryType.Pistol ? " / Pistol" : " / Rocket Launcher";
            }

            if (_sampleResult != null)
                text += $"\n<b>Speed sample</b>  {_sampleResult}";

            if (showHelp)
            {
                text += "\n\n<size=14>" +
                        "WASD move · Mouse look · Space jump · Q roll · Shift + Q dive roll\n" +
                        "Shift sprint · double-tap Shift = tactical sprint · C or Ctrl crouch\n" +
                        (motor.settings.slideInputMode == SlideInputMode.Hold
                            ? "Hold C while sprinting = slide (release to stand) · Shift mid-slide = slide cancel\n"
                            : "Tap C while sprinting = slide · tap C or Shift again = slide cancel\n") +
                        "Space at a low wall = vault · Space at a ledge = climb\n" +
                        "Space at a high ledge = hang, Space again = climb, C or back = let go\n" +
                        (motor.settings.directMovement
                            ? "Ramp landing cancels uphill momentum · Hold forward to walk up gentle slopes\n"
                            : "Bhop: jump again the moment you land, hold A or D and turn the mouse the same way\n") +
                        "R respawn · F1 auto-bhop · F2 hide help · F3 sample speed\n" +
                        "Wheel cycle · 1 primary · 2 secondary · 3 melee · V change view\n" +
                        "LMB fire animation · RMB aim · F reload · Shift+F tactical reload\n" +
                        "F4 aim settings · Esc free mouse</size>";
            }

            var rect = new Rect(16, 12, 720, 400);
            var shadow = new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height);
            var old = _style.normal.textColor;
            _style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(shadow, text, _style);
            _style.normal.textColor = old;
            GUI.Label(rect, text, _style);
        }

    }
}
