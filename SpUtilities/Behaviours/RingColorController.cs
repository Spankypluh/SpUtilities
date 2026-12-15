using GorillaTag;
using UnityEngine;

namespace SpUtilities;

public class RingColorController : MonoBehaviour
{
    private const float DarkFloor = 0.12f;

    private Renderer _top;
    private Renderer _bottom;
    private bool _subscribed;

    public void Initialize(GameObject uiObject)
    {
        if (uiObject == null) return;

        Transform root = uiObject.transform;
        _top = FindRingRenderer(root, Constants.RingTopName);
        _bottom = FindRingRenderer(root, Constants.RingBottomName);

        TrySubscribe();
    }

    public void Update() => TrySubscribe();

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
