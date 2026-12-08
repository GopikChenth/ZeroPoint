using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace ZeroPoint.Player
{
    // Created on demand so existing scenes can use the same settings panel.
    sealed class PlayerAimMenu
    {
        readonly GameObject _root;
        readonly Font _font;
        Action _refresh;

        static readonly Color PanelColor = new Color32(19, 28, 36, 250);
        static readonly Color TrackColor = new Color32(52, 71, 82, 255);
        static readonly Color AccentColor = new Color32(127, 218, 207, 255);

        public PlayerAimMenu(PlayerInputReader input)
        {
            var prefs = input.AimSettings;
            var rig = Camera.main ? Camera.main.GetComponent<PlayerCameraRig>() : null;
            var view = rig && rig.settings ? rig.settings.view : new CameraSettings.View();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _root = new GameObject("AimSettingsMenu", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(_root, input.gameObject.scene);
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = _root.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            _root.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            if (!EventSystem.current)
            {
                var events = new GameObject("AimSettingsInput", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(_root.transform, false);
            }

            var panel = CreateRect("Panel", _root.transform, new Vector2(0.5f, 0.5f), 0, 0, 460, 420);
            var background = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = PanelColor;
            background.raycastTarget = false;
            AddText("Aim settings", panel, 0, 179, 408, 34, 28);

            AddSlider(panel, "Mouse sensitivity", 122, 0.01f, 0.40f, 1000f, "0.000",
                () => prefs.MouseSensitivity ?? input.mouseSensitivity, value => prefs.MouseSensitivity = value);
            AddSlider(panel, "Aim sensitivity multiplier", 65, 0.10f, 1.50f, 100f, "0.00×",
                () => prefs.AimMultiplier, value => prefs.AimMultiplier = value);
            AddSlider(panel, "First-person horizontal FOV", 8, 60f, 120f, 1f, "0°",
                () => prefs.FirstPersonFov ?? view.firstPersonFov, value => prefs.FirstPersonFov = value);
            AddSlider(panel, "Third-person horizontal FOV", -49, 40f, 110f, 1f, "0°",
                () => prefs.ThirdPersonFov ?? view.thirdPersonFov, value => prefs.ThirdPersonFov = value);
            AddSlider(panel, "Camera motion", -106, 0f, 1f, 100f, "0%",
                () => prefs.CameraMotion, value => prefs.CameraMotion = value);

            AddButton(panel, "Reset defaults", -96, () =>
            {
                prefs.Reset();
                _refresh?.Invoke();
            });
            AddButton(panel, "Done", 96, () => input.SetSettingsOpen(false));
        }

        public void SetVisible(bool visible)
        {
            if (!_root) return;
            if (visible) _refresh?.Invoke();
            _root.SetActive(visible);
        }

        public void Destroy()
        {
            if (_root) UnityEngine.Object.Destroy(_root);
        }

        void AddSlider(RectTransform panel, string title, float y, float min, float max, float precision,
            string format, Func<float> read, Action<float> write)
        {
            AddText(title, panel, -44, y + 25, 320, 24, 16);
            var valueLabel = AddText("", panel, 164, y + 25, 80, 24, 16);
            valueLabel.alignment = TextAnchor.MiddleRight;
            var root = CreateRect(title, panel, new Vector2(0.5f, 0.5f), 0, y, 408, 24);
            var hitArea = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            hitArea.color = new Color(TrackColor.r, TrackColor.g, TrackColor.b, 0.15f);
            var track = CreateRect("Track", root, new Vector2(0.5f, 0.5f), 0, 0, 408, 5);
            var trackImage = track.gameObject.AddComponent<UnityEngine.UI.Image>();
            trackImage.color = TrackColor;
            trackImage.raycastTarget = false;

            var handleArea = CreateRect("Handle Area", root, new Vector2(0.5f, 0.5f), 0, 0, 390, 24);
            var handle = CreateRect("Handle", handleArea, new Vector2(0f, 0.5f), 0, 0, 18, 18);
            var handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>();
            handleImage.color = AccentColor;
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.minValue = min;
            slider.maxValue = max;

            _refresh += () =>
            {
                float value = read();
                slider.SetValueWithoutNotify(value);
                valueLabel.text = value.ToString(format);
            };
            slider.onValueChanged.AddListener(raw =>
            {
                float value = Mathf.Round(raw * precision) / precision;
                slider.SetValueWithoutNotify(value);
                write(value);
                valueLabel.text = value.ToString(format);
            });
        }

        void AddButton(RectTransform panel, string caption, float x, UnityAction action)
        {
            var rect = CreateRect(caption, panel, new Vector2(0.5f, 0.5f), x, -169, 180, 38);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = TrackColor;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            AddText(caption, rect, 0, 0, 174, 34, 16).alignment = TextAnchor.MiddleCenter;
        }

        UnityEngine.UI.Text AddText(string value, RectTransform parent, float x, float y, float width, float height, int size)
        {
            var rect = CreateRect("Label", parent, new Vector2(0.5f, 0.5f), x, y, width, height);
            var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = _font;
            text.fontSize = size;
            text.text = value;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
