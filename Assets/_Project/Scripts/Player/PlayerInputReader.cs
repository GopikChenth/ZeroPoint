using UnityEngine;
using UnityEngine.InputSystem;

namespace ZeroPoint.Player
{
    public enum EquipmentSlot { Primary = 1, Secondary, Melee }
    public enum SecondaryType { Pistol, RocketLauncher }

    /// <summary>
    /// Reads keyboard/mouse and gamepad every frame and hands the movement code one
    /// PlayerInputState per tick. Look is applied per frame so aiming never lags.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        [Header("Loadout")]
        [SerializeField] SecondaryType secondary = SecondaryType.RocketLauncher;
        [Tooltip("Use the Zero Point third-person motor, camera, animation and combat. Disable before Play for the legacy controller.")]
        public bool useThirdPerson = true;
        [Tooltip("Airborne steering as a fraction of ground acceleration. Basic = 0.35.")]
        [Range(0,1)] public float thirdPersonAirControl = .35f;
        public bool thirdPersonFootIK = true;
        [InspectorName("TPS Slide")]
        public ZeroPoint.ThirdPerson.ThirdPersonSlideSettings tpsSlide = new ZeroPoint.ThirdPerson.ThirdPersonSlideSettings();
        [InspectorName("COD TPP Camera")]
        public ZeroPoint.ThirdPerson.ThirdPersonCameraSettings tpsCamera = new ZeroPoint.ThirdPerson.ThirdPersonCameraSettings();
        public SecondaryType Secondary => secondary;

        [Header("Look")]
        [Tooltip("Degrees per mouse count.")]
        public float mouseSensitivity = 0.08f;
        [Tooltip("Degrees per second at full stick.")]
        public float gamepadLookSpeed = 220f;
        public bool invertY = false;
        public float maxPitch = 89f;

        public float Yaw { get; private set; }
        /// <summary>Current stick/WASD value (for animation; movement uses ConsumeTickInput).</summary>
        public Vector2 CurrentMove => !SettingsOpen && _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool SprintHeld => !SettingsOpen && _sprint != null && _sprint.IsPressed();
        /// <summary>Aim down sights held (right mouse / left trigger).</summary>
        public bool AimHeld => !SettingsOpen && _aim != null && _aim.IsPressed();
        public float Pitch { get; private set; }
        public bool ResetPressedThisFrame { get; private set; }
        public PlayerAimSettings AimSettings { get; private set; }
        public bool SettingsOpen { get; private set; }
        public EquipmentSlot SelectedSlot { get; private set; } = EquipmentSlot.Primary;
        internal RifleAnimation WeaponAnimation { get; private set; }
        internal float WeaponAnimationStart { get; private set; }

        InputAction _move, _lookMouse, _lookStick, _jump, _crouch, _sprint, _reset, _aim;
        bool _jumpLatched, _crouchLatched, _sprintLatched, _dodgeLatched, _discardMouseDelta;
        PlayerAimMenu _aimMenu;

        void Awake()
        {
            Yaw = transform.eulerAngles.y;
            AimSettings = PlayerAimSettings.Load();

            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");

            _lookMouse = new InputAction("LookMouse", InputActionType.PassThrough, "<Mouse>/delta");
            _lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _crouch = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/c");
            _crouch.AddBinding("<Keyboard>/leftCtrl");
            _crouch.AddBinding("<Gamepad>/buttonEast");

            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");

            _reset = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");
            _reset.AddBinding("<Gamepad>/select");

            _aim = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            _aim.AddBinding("<Gamepad>/leftTrigger");
        }

        void OnEnable()
        {
            _move.Enable(); _lookMouse.Enable(); _lookStick.Enable();
            _jump.Enable(); _crouch.Enable(); _sprint.Enable(); _reset.Enable(); _aim.Enable();
            LockCursor(true);
        }

        void OnDisable()
        {
            if (SettingsOpen) AimSettings.Save();
            SettingsOpen = false;
            _aimMenu?.SetVisible(false);
            _move.Disable(); _lookMouse.Disable(); _lookStick.Disable();
            _jump.Disable(); _crouch.Disable(); _sprint.Disable(); _reset.Disable(); _aim.Disable();
            LockCursor(false);
        }

        void OnDestroy()
        {
            _aimMenu?.Destroy();
            _move.Dispose(); _lookMouse.Dispose(); _lookStick.Dispose();
            _jump.Dispose(); _crouch.Dispose(); _sprint.Dispose(); _reset.Dispose(); _aim.Dispose();
        }

        void SelectSlot(EquipmentSlot slot)
        {
            if (SelectedSlot == slot) return;
            SelectedSlot = slot;
            WeaponAnimation = RifleAnimation.None;
        }

        void CycleSlot(float wheel)
        {
            // Different mice report different wheel units. Only use direction.
            if (wheel == 0f) return;
            int last = (int)EquipmentSlot.Melee;
            int next = (int)SelectedSlot + (wheel < 0f ? 1 : -1);
            if (next > last) next = (int)EquipmentSlot.Primary;
            if (next < (int)EquipmentSlot.Primary) next = last;
            SelectSlot((EquipmentSlot)next);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.f4Key.wasPressedThisFrame || (SettingsOpen && kb.escapeKey.wasPressedThisFrame)))
            {
                SetSettingsOpen(!SettingsOpen);
                return;
            }
            if (SettingsOpen) return;

            var mouse = Mouse.current;
            if (kb != null && kb.digit1Key.wasPressedThisFrame) SelectSlot(EquipmentSlot.Primary);
            else if (kb != null && kb.digit2Key.wasPressedThisFrame) SelectSlot(EquipmentSlot.Secondary);
            else if (kb != null && kb.digit3Key.wasPressedThisFrame) SelectSlot(EquipmentSlot.Melee);
            else if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                CycleSlot(mouse.scroll.ReadValue().y);

            var gamepad = Gamepad.current;
            if (SelectedSlot == EquipmentSlot.Primary)
            {
                bool reload = (kb != null && kb.fKey.wasPressedThisFrame)
                           || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame);
                bool fire = (Cursor.lockState == CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                         || (gamepad != null && gamepad.rightTrigger.wasPressedThisFrame);
                if (reload || fire)
                {
                    WeaponAnimation = reload ? (SprintHeld ? RifleAnimation.TacticalReload : RifleAnimation.Reload)
                                             : RifleAnimation.Fire;
                    WeaponAnimationStart = Time.time;
                }
            }
            if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);

            if (Cursor.lockState == CursorLockMode.Locked &&
                ((kb != null && kb.qKey.wasPressedThisFrame) ||
                 (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame)))
                _dodgeLatched = true;
            if (_jump.WasPressedThisFrame()) _jumpLatched = true;
            if (_crouch.WasPressedThisFrame()) _crouchLatched = true;
            if (_sprint.WasPressedThisFrame()) _sprintLatched = true;
            ResetPressedThisFrame = _reset.WasPressedThisFrame();

            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 mouseDelta = _discardMouseDelta
                ? Vector2.zero
                : AimSettings.MouseLookDegrees(_lookMouse.ReadValue<Vector2>(), mouseSensitivity, AimHeld);
            _discardMouseDelta = false;
            Vector2 stick = _lookStick.ReadValue<Vector2>() * (gamepadLookSpeed * Time.deltaTime);
            Vector2 look = mouseDelta + stick;

            Yaw = Mathf.Repeat(Yaw + look.x, 360f);
            Pitch = Mathf.Clamp(Pitch + (invertY ? look.y : -look.y), -maxPitch, maxPitch);
        }

        /// <summary>Called once per movement tick. Clears the one-shot "pressed" flags.</summary>
        public PlayerInputState ConsumeTickInput()
        {
            if (SettingsOpen) return new PlayerInputState { Yaw = Yaw, Pitch = Pitch };

            var state = new PlayerInputState
            {
                Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f),
                Yaw = Yaw,
                Pitch = Pitch,
                AimHeld = this.AimHeld,
                JumpHeld = _jump.IsPressed(),
                JumpPressed = _jumpLatched,
                DodgePressed = _dodgeLatched,
                CrouchHeld = _crouch.IsPressed(),
                CrouchPressed = _crouchLatched,
                SprintHeld = _sprint.IsPressed(),
                SprintPressed = _sprintLatched,
            };
            _jumpLatched = _crouchLatched = _sprintLatched = _dodgeLatched = false;
            return state;
        }

        public void ClearPendingPresses()
        {
            _jumpLatched = _crouchLatched = _sprintLatched = _dodgeLatched = false;
            ResetPressedThisFrame = false;
        }

        public void SetLook(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        }

        public void SetSettingsOpen(bool open)
        {
            if (SettingsOpen == open) return;
            SettingsOpen = open;
            ClearPendingPresses();
            LockCursor(!open);
            if (open)
            {
                _aimMenu ??= new PlayerAimMenu(this);
                _aimMenu.SetVisible(true);
            }
            else
            {
                _aimMenu?.SetVisible(false);
                AimSettings.Save();
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused) _discardMouseDelta = true;
        }

        void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (locked) _discardMouseDelta = true;
        }
    }
}
