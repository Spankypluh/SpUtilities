using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities;

public class PageSystem : MonoBehaviour
{
    private readonly List<Transform> _pages = [];
    private readonly List<string> _titles = [];
    private readonly PressDetector _triggerPress = new();

    private ExpandController _expand;
    private int _current;

    public int CurrentPage => _current;
    public int PageCount => _pages.Count;

    public string GetPageTitle(int index) =>
        index >= 0 && index < _titles.Count ? _titles[index] : $"Page {index + 1}";

    public void Initialize(GameObject uiObject, ExpandController expand)
    {
        _expand = expand;
        if (uiObject == null) return;

        Transform canvas = NameUtils.FindChildRecursive(uiObject.transform, Constants.CanvasName);
        if (canvas == null)
        {
            Logging.Warning($"No '{Constants.CanvasName}' under the UI, so there are no pages to show.");
            return;
        }

        foreach (Type type in DiscoverPageTypes())
            RegisterPage(uiObject, canvas, type);

        HideStrayRoots(canvas);

        SetPage(0);
    }

    private void HideStrayRoots(Transform canvas)
    {
        for (int i = 0; i < canvas.childCount; i++)
        {
            Transform child = canvas.GetChild(i);
            if (child != null && !_pages.Contains(child))
                child.gameObject.SetActive(false);
        }
    }

    public void SetPage(int index)
    {
        int count = _pages.Count;
        if (count == 0) return;

        _current = ((index % count) + count) % count;

        for (int i = 0; i < count; i++)
        {
            if (_pages[i] != null)
                _pages[i].gameObject.SetActive(i == _current);
        }
    }

    public void CycleNext()
    {
        if (_pages.Count < 2) return;
        SetPage(_current + 1);
    }

    public void Update()
    {
        if (_expand == null || !_expand.IsOpen)
        {
            _triggerPress.Release();
            return;
        }

        if (_triggerPress.Pressed(ControllerInput.TriggerHeld(XRNode.LeftHand)))
            CycleNext();
    }

    private void RegisterPage(GameObject uiObject, Transform canvas, Type type)
    {
        SpUIPageAttribute attribute = (SpUIPageAttribute)Attribute.GetCustomAttribute(type, typeof(SpUIPageAttribute));
        if (attribute == null) return;

        Transform root = NameUtils.FindChildRecursive(canvas, attribute.Name)
            ?? CreatePageRoot(canvas, attribute);

        if (!_pages.Contains(root))
        {
            _pages.Add(root);
            _titles.Add(string.IsNullOrEmpty(attribute.Title) ? attribute.Name : attribute.Title);
        }

        Component page = root.GetComponent(type) ?? root.gameObject.AddComponent(type);
        if (page is IUIComponent uiComponent)
            uiComponent.Initialize(uiObject, _expand);

        PageChrome chrome = new PageChrome(root);
        if (!string.IsNullOrEmpty(attribute.Title))
            chrome.SetTitle(attribute.Title);

        if (attribute.Description != null)
            chrome.SetDescription(attribute.Description);
    }

    private static Transform CreatePageRoot(Transform canvas, SpUIPageAttribute attribute)
    {
        Transform template = string.IsNullOrEmpty(attribute.Template)
            ? null
            : NameUtils.FindChildRecursive(canvas, attribute.Template);

        if (template != null)
            return ClonePage(canvas, attribute.Name, template);

        Transform created = new GameObject(attribute.Name, typeof(RectTransform)).transform;
        created.SetParent(canvas, false);

        Transform sibling = FindSiblingPage(canvas);
        if (sibling != null && sibling is RectTransform siblingRect && created is RectTransform createdRect)
        {
            createdRect.anchorMin = siblingRect.anchorMin;
            createdRect.anchorMax = siblingRect.anchorMax;
            createdRect.pivot = siblingRect.pivot;
            createdRect.sizeDelta = siblingRect.sizeDelta;
            createdRect.anchoredPosition = siblingRect.anchoredPosition;
        }

        return created;
    }

    private static Transform ClonePage(Transform canvas, string name, Transform template)
    {
        GameObject clone = Instantiate(template.gameObject, canvas);
        clone.name = name;

        foreach (MonoBehaviour behaviour in clone.GetComponents<MonoBehaviour>())
        {
            if (behaviour is IUIComponent)
                DestroyImmediate(behaviour);
        }

        return clone.transform;
    }

    private static Transform FindSiblingPage(Transform canvas)
    {
        for (int i = 0; i < canvas.childCount; i++)
        {
            Transform child = canvas.GetChild(i);
            if (child is RectTransform) return child;
        }

        return null;
    }

    private static IEnumerable<Type> DiscoverPageTypes()
    {
        Type attributeType = typeof(SpUIPageAttribute);

        Type[] types;
        try
        {
            types = attributeType.Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types;
        }

        List<(int Order, string Name, Type Type)> pages = new List<(int Order, string Name, Type Type)>(types.Length);
        foreach (Type type in types)
        {
            if (type == null || type.IsAbstract || type.IsInterface) continue;
            if (!typeof(MonoBehaviour).IsAssignableFrom(type)) continue;
            if (!(Attribute.GetCustomAttribute(type, attributeType) is SpUIPageAttribute attribute)) continue;

            pages.Add((attribute.Order, type.Name, type));
        }

        pages.Sort((a, b) => a.Order != b.Order
            ? a.Order.CompareTo(b.Order)
            : string.CompareOrdinal(a.Name, b.Name));

        Type[] ordered = new Type[pages.Count];
        for (int i = 0; i < pages.Count; i++)
            ordered[i] = pages[i].Type;

        return ordered;
    }
}
