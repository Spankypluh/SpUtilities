using BepInEx.Configuration;
using SpUtilities.Mods;
using SpUtilities.Pages;
using System;
using UnityEngine;

namespace SpUtilities
{
    public enum UiPlacement
    {
        Forearm = 0,
        Camera = 1,
    }

    internal static class ModConfig
    {
        private static ConfigFile _file;
        private static ConfigEntry<float> _cameraOffsetX;
        private static ConfigEntry<float> _cameraOffsetY;
        private static ConfigEntry<float> _cameraYaw;
        private static ConfigEntry<float> _tagAuraRadius;
        private static ConfigEntry<bool> _showBadgeTags;
        private static ConfigEntry<bool> _showPlayerColors;
        private static ConfigEntry<bool> _showInvalidFlag;
        private static ConfigEntry<bool> _mirrorRemoteUi;
        private static ConfigEntry<bool> _enableDesktopKeys;
        private static ConfigEntry<float> _lookOpenAngle;
        private static ConfigEntry<float> _lookCloseAngle;
        private static ConfigEntry<float> _flySpeed;

        public static UiPlacement EffectivePlacement =>
            UnityEngine.XR.XRSettings.isDeviceActive ? UiPlacement.Forearm : UiPlacement.Camera;

        public static float CameraOffsetX
        {
            get => Get(_cameraOffsetX, 0f);
            set => Set(_cameraOffsetX, value);
        }

        public static float CameraOffsetY
        {
            get => Get(_cameraOffsetY, 0f);
            set => Set(_cameraOffsetY, value);
        }

        public static float CameraYaw
        {
            get => Get(_cameraYaw, 0f);
            set => Set(_cameraYaw, value);
        }

        public static bool EnableDesktopKeys
        {
            get => Get(_enableDesktopKeys);
            set => Set(_enableDesktopKeys, value);
        }

        public static bool ShowBadgeTags
        {
            get => Get(_showBadgeTags);
            set => Set(_showBadgeTags, value);
        }

        public static bool ShowPlayerColors
        {
            get => Get(_showPlayerColors);
            set => Set(_showPlayerColors, value);
        }

        public static bool ShowInvalidFlag
        {
            get => Get(_showInvalidFlag, true);
            set => Set(_showInvalidFlag, value);
        }

        public static float LookOpenAngle
        {
            get => Get(_lookOpenAngle, 42f);
            set => Set(_lookOpenAngle, value);
        }

        public static float LookCloseAngle
        {
            get => Mathf.Max(Get(_lookCloseAngle, 50f), LookOpenAngle + 2f);
            set => Set(_lookCloseAngle, value);
        }

        public static bool MirrorRemoteUi
        {
            get => Get(_mirrorRemoteUi);
            set => Set(_mirrorRemoteUi, value);
        }

        public static float TagAuraRadius
        {
            get => Get(_tagAuraRadius, 2.5f);
            set => Set(_tagAuraRadius, value);
        }

        public static float FlySpeed
        {
            get => Get(_flySpeed, 10f);
            set => Set(_flySpeed, value);
        }

        public static void TurnCamera(float degrees)
        {
            float yaw = CameraYaw + degrees;
            if (yaw > 180f) yaw -= 360f;
            if (yaw < -180f) yaw += 360f;

            CameraYaw = yaw;
        }

        public static bool GetModState(string modName)
        {
            if (_file == null || string.IsNullOrEmpty(modName)) return false;

            return _file.Bind("Mods", modName, false).Value;
        }

        public static void SetModState(string modName, bool value)
        {
            if (_file == null || string.IsNullOrEmpty(modName)) return;

            _file.Bind("Mods", modName, false).Value = value;
        }

        public static void Bind(ConfigFile file)
        {
            _file = file;

            _cameraOffsetX = file.Bind("UI", "CameraOffsetX", 0f,
                new ConfigDescription(
                    "Camera mode: horizontal shift, negative moves it left.",
                    new AcceptableValueRange<float>(-1f, 1f)));

            _cameraOffsetY = file.Bind("UI", "CameraOffsetY", 0f,
                new ConfigDescription(
                    "Camera mode: vertical shift, positive moves it up.",
                    new AcceptableValueRange<float>(-1f, 1f)));

            _cameraYaw = file.Bind("UI", "CameraYaw", 0f,
                new ConfigDescription(
                    "Camera mode: turn the UI around if you can see its back or the text looks mirrored.",
                    new AcceptableValueRange<float>(-180f, 180f)));

            _showBadgeTags = file.Bind("Scoreboard", "ShowBadgeTags", true,
                "Show the earned badge next to each player's name.");

            _showPlayerColors = file.Bind("Scoreboard", "ShowPlayerColors", true,
                "Show each player's colour swatch on the scoreboard.");

            _showInvalidFlag = file.Bind("Scoreboard", "ShowInvalidFlag", true,
                "Show a red Invalid Cosmetic tag on players wearing something they don't own.");

            _lookOpenAngle = file.Bind("UI", "LookOpenAngle", 42f,
                new ConfigDescription(
                    "Forearm UI: head angle at which the UI opens.",
                    new AcceptableValueRange<float>(30f, 48f)));

            _lookCloseAngle = file.Bind("UI", "LookCloseAngle", 50f,
                new ConfigDescription(
                    "Forearm UI: head angle at which the UI closes; kept at least 2 degrees above the open angle.",
                    new AcceptableValueRange<float>(32f, 60f)));

            _flySpeed = file.Bind("Mods", "FlySpeed", 10f,
                new ConfigDescription(
                    "Fly: metres per second before player scale.",
                    new AcceptableValueRange<float>(4f, 20f)));

            _mirrorRemoteUi = file.Bind("Networking", "MirrorRemoteUi", true,
                "Show a stand-in of the forearm UI on other players who run this mod.");

            _enableDesktopKeys = file.Bind("Desktop", "EnableKeys", true,
                "Let the desktop window drive the UI with the keyboard (arrows and Enter).");

            _tagAuraRadius = file.Bind("TagAura", "Radius", 2.5f,
                new ConfigDescription(
                    "Tag Aura: how far around you the aura tags, in metres.",
                    new AcceptableValueRange<float>(0.5f, 10f)));
        }

        private static bool Get(ConfigEntry<bool> entry) => entry != null && entry.Value;

        private static void Set(ConfigEntry<bool> entry, bool value)
        {
            if (entry != null) entry.Value = value;
        }

        private static T Get<T>(ConfigEntry<T> entry, T fallback) => entry != null ? entry.Value : fallback;

        private static void Set<T>(ConfigEntry<T> entry, T value)
        {
            if (entry != null) entry.Value = value;
        }
    }
}
