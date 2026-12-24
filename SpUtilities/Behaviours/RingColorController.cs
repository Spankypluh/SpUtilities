using GorillaTag;
using Photon.Realtime;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal class RingColorController : MonoBehaviour
    {
        private const float DarkFloor = 0.12f;
        private const float FadeSpeed = 1.6f;
        private const float SnapDistance = 0.001f;

        private Renderer _top;
        private Renderer _bottom;
        private bool _subscribed;
        private bool _isMirror;
        private Player _owner;
        private Color _lastOwnerColor;
        private bool _hasOwnerColor;

        private bool _hasBase;
        private Color _baseTop;
        private Color _baseBottom;

        private bool _accentActive;
        private Color _accentTop;
        private Color _accentBottom;

        private bool _hasTarget;
        private Color _targetTop;
        private Color _targetBottom;

        private bool _hasCurrent;
        private Color _currentTop;
        private Color _currentBottom;

        private Color _appliedTop;
        private Color _appliedBottom;

        public void Initialize(GameObject uiObject)
        {
            if (uiObject == null) return;

            Transform root = uiObject.transform;
            _top = FindRingRenderer(root, Constants.RingTopName);
            _bottom = FindRingRenderer(root, Constants.RingBottomName);

            TrySubscribe();
        }

        public void InitializeMirror(GameObject uiObject, Player owner)
        {
            if (uiObject == null) return;

            Transform root = uiObject.transform;
            _top = FindRingRenderer(root, Constants.RingTopName);
            _bottom = FindRingRenderer(root, Constants.RingBottomName);

            _isMirror = true;
            _owner = owner;
        }

        public void SetAccent(Color top, Color bottom)
        {
            _accentTop = AvoidBlack(top);
            _accentBottom = AvoidBlack(bottom);
            _accentActive = true;
            RecomputeTargets();
        }

        public void ClearAccent()
        {
            if (!_accentActive) return;

            _accentActive = false;
            RecomputeTargets();
        }

        public void Update()
        {
            if (_isMirror)
                PollOwnerColor();
            else
                TrySubscribe();

            Tick();
        }

        private void Tick()
        {
            if (!_hasTarget) return;

            float blend = 1f - Mathf.Exp(-FadeSpeed * Time.unscaledDeltaTime);
            _currentTop = Color.Lerp(_currentTop, _targetTop, blend);
            _currentBottom = Color.Lerp(_currentBottom, _targetBottom, blend);

            if (Distance(_currentTop, _targetTop) < SnapDistance) _currentTop = _targetTop;
            if (Distance(_currentBottom, _targetBottom) < SnapDistance) _currentBottom = _targetBottom;

            if (_currentTop != _appliedTop)
            {
                _appliedTop = _currentTop;
                Apply(_top, _currentTop);
            }

            if (_currentBottom != _appliedBottom)
            {
                _appliedBottom = _currentBottom;
                Apply(_bottom, _currentBottom);
            }
        }

        private static float Distance(Color a, Color b) =>
            Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));

        private void PollOwnerColor()
        {
            VRRig rig = _owner != null ? RigLocator.FindRig(_owner) : null;
            if (rig == null) return;

            Color color = rig.playerColor;
            if (_hasOwnerColor && color == _lastOwnerColor) return;

            _lastOwnerColor = color;
            _hasOwnerColor = true;
            HandleColorChanged(color);
        }

        public void OnDestroy()
        {
            VRRig rig = RigLocator.LocalRig;
            if (_subscribed && rig != null)
                rig.OnColorChanged -= HandleColorChanged;

            _subscribed = false;
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;

            VRRig rig = RigLocator.LocalRig;
            if (rig == null) return;

            rig.OnColorChanged += HandleColorChanged;
            _subscribed = true;
            HandleColorChanged(rig.playerColor);
        }

        private void HandleColorChanged(Color newColor)
        {
            _baseTop = AvoidBlack(newColor);
            _baseBottom = AvoidBlack(GetComplement(_baseTop));
            _hasBase = true;

            if (!_hasCurrent)
            {
                _currentTop = _baseTop;
                _currentBottom = _baseBottom;
                _hasCurrent = true;
            }

            RecomputeTargets();
        }

        private void RecomputeTargets()
        {
            if (_accentActive)
            {
                _targetTop = _accentTop;
                _targetBottom = _accentBottom;
            }
            else if (_hasBase)
            {
                _targetTop = _baseTop;
                _targetBottom = _baseBottom;
            }
            else
            {
                return;
            }

            _hasTarget = true;

            if (!_hasCurrent)
            {
                _currentTop = _targetTop;
                _currentBottom = _targetBottom;
                _hasCurrent = true;
            }
        }

        private static void Apply(Renderer renderer, Color color)
        {
            if (renderer != null)
                renderer.material.color = color;
        }

        private static Renderer FindRingRenderer(Transform root, string ringName)
        {
            Transform ring = NameUtils.FindChildRecursive(root, ringName);
            return ring != null ? ring.GetComponentInChildren<Renderer>() : null;
        }

        private static Color GetComplement(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            hue = (hue - 1f / 6f + 1f) % 1f;
            return Color.HSVToRGB(hue, saturation, value);
        }

        private static Color AvoidBlack(Color color)
        {
            bool tooDark = color.r <= DarkFloor && color.g <= DarkFloor && color.b <= DarkFloor;
            return tooDark ? new Color(DarkFloor, DarkFloor, DarkFloor) : color;
        }
    }
}
