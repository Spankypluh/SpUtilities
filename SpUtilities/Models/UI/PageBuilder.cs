using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities;

internal sealed class PageLine
{
    public Func<string> Label { get; }
    public Func<string> Value { get; }
    public Func<Color?> Swatch { get; }
    public Action OnPress { get; }

    public bool Selectable => OnPress != null;

    public PageLine(Func<string> label, Func<string> value, Func<Color?> swatch, Action onPress)
    {
        Label = label;
        Value = value;
        Swatch = swatch;
        OnPress = onPress;
    }
}

internal sealed class PageBuilder
{
    private const string OnValue = "<color=#4CE07A>on</color>";
    private const string OffValue = "<color=#E05C5C>off</color>";
    private const string HintColor = "#8C8C8C";

    private readonly List<PageLine> _lines = [];

    public IReadOnlyList<PageLine> Lines => _lines;

    public static PageBuilder Create() => new PageBuilder();

    internal static string StatusLabel(bool enabled) =>
        enabled ? $"{OnValue}" : $"{OffValue}";

    public PageBuilder AddText(string text) => AddLine(() => text);

    public PageBuilder AddLive(Func<string> text) => AddLine(text);

    public PageBuilder AddHint(string text) =>
        AddLine(() => $"<color={HintColor}>{text}</color>");

    public PageBuilder AddToggle(string label, Func<bool> get, Action<bool> set)
    {
        if (get == null || set == null) return this;

        return AddLine(
            () => label,
            () => get() ? OnValue : OffValue,
            () => set(!get()));
    }

    public PageBuilder AddButton(string label, Action onPress)
    {
        if (onPress == null) return this;
        return AddLine(() => label, null, onPress);
    }

    public PageBuilder AddSwatchLine(Func<string> label, Func<Color?> swatch) =>
        AddLine(label, null, null, swatch);

    public PageBuilder AddLine(
        Func<string> label,
        Func<string> value = null,
        Action onPress = null,
        Func<Color?> swatch = null)
    {
        if (label != null)
            _lines.Add(new PageLine(label, value, swatch, onPress));

        return this;
    }

    public void Clear() => _lines.Clear();
}
