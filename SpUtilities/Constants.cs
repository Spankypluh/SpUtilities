using UnityEngine;

namespace SpUtilities;

internal static class Constants
{
    public const string BundlePath = "SpUtilities.Content.spui";
    public const string UiPrefabName = "SpUI";
    public const string RemoteUiPrefabName = "DummyUI";

    public const string CanvasName = "Canvas";
    public const string RingName = "Ring";
    public const string RingTopName = "RingTop";
    public const string RingBottomName = "RingBottom";

    public static readonly string[] ExpandTargetNames = { "Base", "Base (1)", "Outer", "RingColors", "Dots" };

    public static readonly Vector3 UiRotation = new Vector3(22.7687f, 261.2902f, 85.2904f);
    public static readonly Vector3 UiScale = new Vector3(0.06f, 0.06f, 0.06f);
    public static readonly Vector3 UiLocalPosition = new Vector3(0f, 0.32f, -0.09f);

    public const float CameraDockDistance = 0.2f;

    public static readonly Vector3 CameraUiScale = UiScale * 2f;

    public static readonly Vector3 RingClosedScale = new Vector3(-24.76688f, -24.76688f, -0.1028607f);

    public static readonly Vector3 RemoteRingClosedScale = new Vector3(-28.26431f, -28.26431f, -0.117386f);

    public static readonly Vector3 RingOpenScale = new Vector3(-138.2118f, -138.2118f, -0.5740148f);
}
