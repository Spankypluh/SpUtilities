using GorillaTag;
using Photon.Realtime;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal class RingColorController : MonoBehaviour
    {
        private const float DarkFloor = 0.12f;

        private Renderer _top;
        private Renderer _bottom;
        private bool _subscribed;
        private bool _isMirror;
        private Player _owner;
        private Color _lastOwnerColor;
        private bool _hasOwnerColor;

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

        public void Update()
        {
            if (_isMirror)
            {
                PollOwnerColor();
                return;
            }

            TrySubscribe();
        }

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
            Color playerColor = AvoidBlack(newColor);
            Apply(_top, playerColor);
            Apply(_bottom, AvoidBlack(GetComplement(playerColor)));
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
