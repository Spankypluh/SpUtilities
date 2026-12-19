using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities.Tools
{
    internal static class ModInput
    {
        public static bool FlyHeld =>
            DesktopKeys.Held(KeyCode.F) || PrimaryHeld(XRNode.RightHand) || PrimaryHeld(XRNode.LeftHand);

        public static bool TagGunHeld =>
            DesktopKeys.Held(KeyCode.Mouse0) || RightTriggerHeld();

        public static bool TagGunAimHeld =>
            DesktopKeys.Held(KeyCode.Mouse1) || GripHeld(XRNode.RightHand);

        public static bool ButtonGunHeld =>
            DesktopKeys.Held(KeyCode.Mouse1) || GripHeld(XRNode.RightHand);

        public static bool ButtonGunPress =>
            DesktopKeys.Held(KeyCode.Mouse0) || RightTriggerHeld();

        public static bool TagAuraHeld =>
            DesktopKeys.Held(KeyCode.Mouse0) || GripHeld(XRNode.LeftHand) || GripHeld(XRNode.RightHand);

        private static bool GripHeld(XRNode hand)
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            return poller != null && ControllerInputPoller.GripFloat(hand) > 0.5f;
        }

        private static bool RightTriggerHeld()
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            return poller != null && ControllerInputPoller.TriggerFloat(XRNode.RightHand) > 0.5f;
        }

        private static bool PrimaryHeld(XRNode hand)
        {
            ControllerInputPoller poller = ControllerInputPoller.instance;
            if (poller != null)
            {
                bool gameSays = hand == XRNode.RightHand
                    ? poller.rightControllerPrimaryButton || poller.rightControllerSecondaryButton
                    : poller.leftControllerPrimaryButton || poller.leftControllerSecondaryButton;

                if (gameSays) return true;
            }

            InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
            if (!device.isValid) return false;

            return (device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary) && primary)
                || (device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondary) && secondary);
        }
    }
}
