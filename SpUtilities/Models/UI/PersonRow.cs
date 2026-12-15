using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities;

internal static class PageParts
{
    public const string GridName = "Grid";
    public const string HeaderName = "Header";
    public const string DescriptionName = "Description";
    public const string RowTemplateName = "Line";
    public const string TextName = "text";
    public const string SwatchName = "Swatch";
    public const string ModNameName = "ModName";
    public const string ToggleName = "Toggle";

    public static Transform FindGrid(Transform pageRoot) =>
        NameUtils.FindChildRecursive(pageRoot, GridName);

    public static Text FindHeader(Transform pageRoot) =>
        NameUtils.FindChildRecursive(pageRoot, HeaderName)?.GetComponentInChildren<Text>(true);

    public static Text FindDescription(Transform pageRoot) =>
        NameUtils.FindChildRecursive(pageRoot, DescriptionName)?.GetComponentInChildren<Text>(true);

    public static GameObject FindTemplate(Transform pageRoot)
    {
        Transform grid = FindGrid(pageRoot);
        Transform template = grid != null ? NameUtils.FindChildRecursive(grid, RowTemplateName) : null;
        template ??= NameUtils.FindChildRecursive(pageRoot, RowTemplateName);
        return template != null ? template.gameObject : null;
    }
}

internal sealed class PersonRow
{
    private readonly GameObject _view;
    private readonly Text _text;
    private readonly Image _swatch;

    private string _label;
    private Color _swatchColor;
    private bool _swatchVisible;
    private bool _textVisible = true;
    private bool _visible = true;

    public PersonRow(Transform root, string textName = null)
    {
        _view = root.gameObject;
        _visible = _view.activeSelf;

        _text = NameUtils.FindChildRecursive(root, textName ?? PageParts.TextName)
            ?.GetComponentInChildren<Text>(true);
        _swatch = NameUtils.FindChildRecursive(root, PageParts.SwatchName)?.GetComponent<Image>();

        if (_text != null) _textVisible = _text.gameObject.activeSelf;
        if (_swatch != null) _swatchVisible = _swatch.gameObject.activeSelf;
    }

    public void SetText(string text)
    {
        if (_text == null) return;
        if (string.Equals(text, _label, StringComparison.Ordinal)) return;

        _label = text;
        _text.text = text;
    }

    public void SetTextVisible(bool visible)
    {
        if (_text == null || _textVisible == visible) return;

        _textVisible = visible;
        _text.gameObject.SetActive(visible);
    }

    public void SetSwatch(Color color, bool visible)
    {
        if (_swatch == null) return;

        bool active = _swatch.gameObject.activeSelf;
        if (_swatchVisible == visible && active == visible && _swatchColor.Equals(color)) return;

        _swatchColor = color;
        _swatchVisible = visible;
        _swatch.color = color;
        _swatch.enabled = visible;

        if (active != visible) _swatch.gameObject.SetActive(visible);
    }

    public void SetActive(bool active)
    {
        if (_visible == active) return;

        _visible = active;
        _view.SetActive(active);
    }
}
