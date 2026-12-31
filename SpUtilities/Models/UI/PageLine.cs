using System;
using UnityEngine;

namespace SpUtilities.Models.UI
{
    internal sealed class PageLine
    {
        public Func<string> Label { get; }
        public Func<string> Value { get; }
        public Func<Color?> Swatch { get; }
        public Func<Material> SwatchMaterial { get; }
        public Func<Symbols> Icon { get; }
        public Func<Symbols> UiIcon { get; }
        public Func<string> UnderText { get; }
        public Action OnPress { get; }

        public bool Selectable => OnPress != null;

        public PageLine(
            Func<string> label,
            Func<string> value,
            Func<Color?> swatch,
            Action onPress,
            Func<Material> swatchMaterial = null,
            Func<Symbols> icon = null,
            Func<Symbols> uiIcon = null,
            Func<string> underText = null)
        {
            Label = label;
            Value = value;
            Swatch = swatch;
            OnPress = onPress;
            SwatchMaterial = swatchMaterial;
            Icon = icon;
            UiIcon = uiIcon;
            UnderText = underText;
        }
    }
}
