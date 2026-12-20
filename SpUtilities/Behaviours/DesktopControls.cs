using SpUtilities.Tools;
using System;
using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities.Behaviours
{
    internal class DesktopControls : MonoBehaviour
    {
        private ExpandController _expand;
        private BaseHandler _handler;

        private bool _keysBroken;

        public void Initialize(ExpandController expand, BaseHandler handler)
        {
            _expand = expand;
            _handler = handler;

            if (!XRSettings.isDeviceActive)
                _expand?.SetManuallyHidden(true);
        }

        public void Update() => PollKeys();

        private void PollKeys()
        {
            if (!ModConfig.EnableDesktopKeys || _keysBroken) return;

            try
            {
                bool toggle = Pressed(KeyCode.U);
                bool up = Pressed(KeyCode.UpArrow);
                bool down = Pressed(KeyCode.DownArrow);
                bool left = Pressed(KeyCode.LeftArrow);
                bool right = Pressed(KeyCode.RightArrow);
                bool select = Pressed(KeyCode.Return) || Pressed(KeyCode.KeypadEnter) || Pressed(KeyCode.Space);

                if (toggle)
                {
                    bool show = _expand == null || _expand.IsManuallyHidden;

                    _expand?.SetManuallyHidden(!show);
                    return;
                }

                if (!Visible)
                {
                    if (up || down || left || right || select)
                        _expand?.SetManuallyHidden(false);

                    return;
                }

                if (up) CyclePage(-1);
                if (down) CyclePage(1);

                if (left) DesktopInput.PulseGrip(XRNode.LeftHand);
                if (right) DesktopInput.PulseGrip(XRNode.RightHand);

                if (select) DesktopInput.PulseTrigger(XRNode.RightHand);
            }
            catch (InvalidOperationException)
            {
                _keysBroken = true;
                Logging.Warning("keyboard shortcuts off, legacy input manager missing");
            }
        }

        private bool Visible => _expand == null || _expand.IsOpen;

        private void CyclePage(int delta)
        {
            if (MessageMenu.Blocked || _handler == null || _handler.PageCount == 0) return;

            _handler.SetPage(_handler.CurrentPage + delta);
        }

        private static bool Pressed(KeyCode key) => DesktopKeys.Pressed(key);
    }
}
