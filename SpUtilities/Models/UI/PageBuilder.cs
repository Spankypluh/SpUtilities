using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Models.UI
{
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

        public PageBuilder AddSwatchLine(
            Func<string> label,
            Func<Color?> swatch,
            Func<Material> material = null,
            Func<Symbols> icon = null,
            Func<Symbols> uiIcon = null,
            Func<string> underText = null) =>
            AddLine(label, null, null, swatch, material, icon, uiIcon, underText);

        public PageBuilder AddLine(
            Func<string> label,
            Func<string> value = null,
            Action onPress = null,
            Func<Color?> swatch = null,
            Func<Material> swatchMaterial = null,
            Func<Symbols> icon = null,
            Func<Symbols> uiIcon = null,
            Func<string> underText = null)
        {
            if (label != null)
                _lines.Add(new PageLine(label, value, swatch, onPress, swatchMaterial, icon, uiIcon, underText));

            return this;
        }

        public void Clear() => _lines.Clear();
    }
}
