using UnityEngine;

namespace SpUtilities;

public class RemoteUI : MonoBehaviour
{
    private const float OpenSpeed = 7.8f;
    private const float MinParentScale = 0.000001f;

    private static readonly string[] StandInOnlyTargets = { "Scoreboard" };

    private UiScaleDriver _driver;
    private bool _isOpen;
    private float _scale;

    public static RemoteUI Create(Transform forearm, bool isOpen)
    {
        GameObject prefab = ContentLoader.LoadContent<GameObject>(Constants.RemoteUiPrefabName);
        if (prefab == null || forearm == null) return null;

        GameObject instance = Instantiate(prefab);
        instance.name = "SpUI_Dummy";
        instance.SetActive(true);

        RemoteUI ui = instance.AddComponent<RemoteUI>();
        ui.Initialize(forearm, isOpen);
        return ui;
    }

    private void Initialize(Transform forearm, bool isOpen)
    {
        _isOpen = isOpen;
        _scale = isOpen ? 1f : 0f;

        transform.SetParent(forearm, false);
        transform.localPosition = Constants.UiLocalPosition;
        transform.localRotation = Quaternion.Euler(Constants.UiRotation);
        transform.localScale = ScaleRelativeToParent(forearm);

        _driver = new UiScaleDriver();
        _driver.Add(NameUtils.FindChildRecursive(transform, Constants.RingName),
            Constants.RemoteRingClosedScale, Constants.RingOpenScale, collapsesToCenter: false);

        foreach (string name in Constants.ExpandTargetNames)
            _driver.Add(NameUtils.FindChildRecursive(transform, name), collapsesToCenter: false);

        foreach (string name in StandInOnlyTargets)
            _driver.Add(NameUtils.FindChildRecursive(transform, name), collapsesToCenter: false);

        UiUtils.RemoveColliders(gameObject);
        _driver.Apply(_scale);
    }

    public void Update()
    {
        if (_driver == null) return;

        _scale = Mathf.Lerp(_scale, _isOpen ? 1f : 0f, Time.deltaTime * OpenSpeed);
        _driver.Apply(_scale);
    }

    public void SetOpen(bool isOpen) => _isOpen = isOpen;

    private static Vector3 ScaleRelativeToParent(Transform parent)
    {
        Vector3 parentScale = parent.lossyScale;
        return new Vector3(
            Constants.UiScale.x / Mathf.Max(Mathf.Abs(parentScale.x), MinParentScale),
            Constants.UiScale.y / Mathf.Max(Mathf.Abs(parentScale.y), MinParentScale),
            Constants.UiScale.z / Mathf.Max(Mathf.Abs(parentScale.z), MinParentScale));
    }
}
