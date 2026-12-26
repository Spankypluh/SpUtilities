using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class DesktopKeys
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private static readonly Dictionary<int, bool> Previous = [];

        private static bool _broken;
        private static bool _inputBroken;

        public static bool Pressed(KeyCode key)
        {
            int virtualKey = VirtualKey(key);
            if (virtualKey == 0) return false;

            bool down = Held(key);

            Previous.TryGetValue(virtualKey, out bool wasDown);
            Previous[virtualKey] = down;

            return down && !wasDown;
        }

        public static bool Held(KeyCode key)
        {
            int virtualKey = VirtualKey(key);
            if (virtualKey == 0) return false;
            if (!Application.isFocused) return false;

            if (_broken) return SafeGetKey(key);

            try
            {
                return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                _broken = true;
                return SafeGetKey(key);
            }
        }

        private static bool SafeGetKey(KeyCode key)
        {
            if (_inputBroken) return false;

            try
            {
                return Input.GetKey(key);
            }
            catch (InvalidOperationException)
            {
                _inputBroken = true;
                return false;
            }
        }

        private static int VirtualKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.UpArrow:
                    return 0x26;
                case KeyCode.DownArrow:
                    return 0x28;
                case KeyCode.LeftArrow:
                    return 0x25;
                case KeyCode.RightArrow:
                    return 0x27;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    return 0x0D;
                case KeyCode.Space:
                    return 0x20;
                case KeyCode.U:
                    return 0x55;
                case KeyCode.R:
                    return 0x52;
                case KeyCode.F:
                    return 0x46;
                case KeyCode.G:
                    return 0x47;
                case KeyCode.T:
                    return 0x54;
                case KeyCode.Mouse0:
                    return 0x01;
                case KeyCode.Mouse1:
                    return 0x02;
                default:
                    return 0;
            }
        }
    }
}
