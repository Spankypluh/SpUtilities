using System;
using BepInEx.Configuration;

namespace SpUtilities;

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
    private static ConfigEntry<bool> _mirrorRemoteUi;
    private static ConfigEntry<bool> _enableDesktopKeys;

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
