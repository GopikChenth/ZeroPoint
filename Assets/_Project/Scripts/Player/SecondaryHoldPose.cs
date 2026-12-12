using UnityEngine;

namespace ZeroPoint.Player
{
    // Optional visual-only prefabs authored in the local space of each rig.
    sealed class SecondaryHoldPose
    {
        GameObject _visual;
        SecondaryType? _loaded;

        public void Show(Transform rig, SecondaryType type, bool viewmodel)
        {
            if (_loaded != type)
            {
                if (_visual)
                {
                    _visual.SetActive(false);
                    Object.Destroy(_visual);
                }
                _loaded = type;
                string variant = viewmodel ? "Viewmodel" : "World";
                var prefab = Resources.Load<GameObject>($"Secondary/{type}/{variant}");
                if (prefab)
                {
                    _visual = Object.Instantiate(prefab, rig, false);
                    foreach (var renderer in _visual.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.gameObject.layer = rig.gameObject.layer;
                        if (viewmodel) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            if (_visual && !_visual.activeSelf) _visual.SetActive(true);
        }

        public void Hide()
        {
            if (_visual && _visual.activeSelf) _visual.SetActive(false);
        }
    }
}
