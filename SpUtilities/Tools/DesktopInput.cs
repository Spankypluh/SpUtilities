using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities.Tools
{
    internal static class DesktopInput
    {
        private const int GripLeft = 0;
        private const int GripRight = 1;
        private const int TriggerLeft = 2;
        private const int TriggerRight = 3;
        private const int MaxFrameAge = 1;

        private static readonly bool[] Held = new bool[4];
        private static readonly int[] HeldFrame = new int[4];

        public static bool GripHeld(XRNode hand) =>
            Read(hand == XRNode.LeftHand ? GripLeft : GripRight);

        public static bool TriggerHeld(XRNode hand) =>
            Read(hand == XRNode.LeftHand ? TriggerLeft : TriggerRight);

        public static void PulseGrip(XRNode hand) =>
            Write(hand == XRNode.LeftHand ? GripLeft : GripRight);

        public static void PulseTrigger(XRNode hand) =>
            Write(hand == XRNode.LeftHand ? TriggerLeft : TriggerRight);

        private static void Write(int key)
        {
            Held[key] = true;
            HeldFrame[key] = Time.frameCount;
        }

        private static bool Read(int key)
        {
            if (!Held[key]) return false;

            Held[key] = false;
            return Time.frameCount - HeldFrame[key] <= MaxFrameAge;
        }
    }
}
