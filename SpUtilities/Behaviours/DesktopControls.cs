using System;
using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities;

public class DesktopControls : MonoBehaviour
{
    private ExpandController _expand;
    private PageSystem _pages;

    private bool _keysBroken;

    public void Initialize(ExpandController expand, PageSystem pages)
    {
        _expand = expand;
        _pages = pages;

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

            if (left) DesktopInput.PulseGrip(XRNode.RightHand);
            if (right) DesktopInput.PulseGrip(XRNode.LeftHand);

            if (select) DesktopInput.PulseTrigger(XRNode.RightHand);
        }
        catch (InvalidOperationException)
        {
            _keysBroken = true;
            Logging.Warning("Keyboard shortcuts are off: the game is not running the legacy input manager.");
        }
    }

    private bool Visible => _expand == null || _expand.IsOpen;

    private void CyclePage(int delta)
    {
        if (_pages == null || _pages.PageCount == 0) return;

        _pages.SetPage(_pages.CurrentPage + delta);
    }

    private static bool Pressed(KeyCode key) => DesktopKeys.Pressed(key);
}
