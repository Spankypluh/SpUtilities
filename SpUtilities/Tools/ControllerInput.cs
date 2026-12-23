using UnityEngine.XR;

namespace SpUtilities.Tools
{
    internal static class ControllerInput
    {
        private const float GripThreshold = 0.25f;
        private const float TriggerThreshold = 0.5f;

        public static bool GripHeld(XRNode hand) =>
            DesktopInput.GripHeld(hand) || PhysicalGripHeld(hand);

        public static bool PhysicalGripHeld(XRNode hand) =>
            ControllerInputPoller.GripFloat(hand) > GripThreshold;

        public static bool TriggerHeld(XRNode hand) =>
            DesktopInput.TriggerHeld(hand) || ControllerInputPoller.TriggerFloat(hand) > TriggerThreshold;

        public static bool PrimaryHeld(XRNode hand) => ButtonHeld(hand, true);

        public static bool SecondaryHeld(XRNode hand) => ButtonHeld(hand, false);

        private static bool ButtonHeld(XRNode hand, bool primary)
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            if (poller != null)
            {
                bool gameSays = hand == XRNode.RightHand
                    ? (primary ? poller.rightControllerPrimaryButton : poller.rightControllerSecondaryButton)
                    : (primary ? poller.leftControllerPrimaryButton : poller.leftControllerSecondaryButton);

                if (gameSays) return true;
            }

            InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
            if (!device.isValid) return false;

            InputFeatureUsage<bool> usage = primary ? CommonUsages.primaryButton : CommonUsages.secondaryButton;
            return device.TryGetFeatureValue(usage, out bool value) && value;
        }
    }

    internal sealed class PressDetector
    {
        private bool _held;

        public bool Pressed(bool held)
        {
            bool pressed = held && !_held;
            _held = held;
            return pressed;
        }

        public void Release() => _held = false;
    }
}
