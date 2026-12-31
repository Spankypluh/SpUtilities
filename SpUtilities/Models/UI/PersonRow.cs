using SpUtilities.Tools;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal sealed class PersonRow
    {
        private const float ArrowGap = 8f;
        private const string ArrowGlyph = ">";

        private readonly GameObject _view;
        private readonly Text _text;
        private readonly Text _underText;
        private readonly Image _swatch;
        private readonly Image _icon;
        private readonly Image _uiIcon;

        private string _label;
        private string _underLabel;
        private Color _swatchColor;
        private bool _swatchVisible;
        private bool _textVisible = true;
        private bool _visible = true;
        private Symbols _iconSymbol = Symbols.None;
        private Symbols _uiIconSymbol = Symbols.None;
        private Text _arrow;
        private readonly Material _defaultMaterial;
        private Material _swatchMaterial;

        public PersonRow(Transform root, string textName = null)
        {
            _view = root.gameObject;
            _visible = _view.activeSelf;

            _text = NameUtils.FindChildRecursive(root, textName ?? PageParts.TextName)
                ?.GetComponentInChildren<Text>(true);
            _underText = NameUtils.FindChildRecursive(root, PageParts.UnderTextName)
                ?.GetComponentInChildren<Text>(true);
            _swatch = NameUtils.FindChildRecursive(root, PageParts.SwatchName)?.GetComponent<Image>();
            _icon = NameUtils.FindChildRecursive(root, PageParts.SpeakerName)?.GetComponent<Image>();
            _uiIcon = NameUtils.FindChildRecursive(root, PageParts.IconName)?.GetComponent<Image>();
            if (_icon != null) _icon.enabled = false;
            if (_uiIcon != null) _uiIcon.enabled = false;

            if (_swatch != null) _defaultMaterial = _swatch.material;
            if (_text != null) _textVisible = _text.gameObject.activeSelf;
            if (_swatch != null) _swatchVisible = _swatch.gameObject.activeSelf;

            SetUnderText(string.Empty);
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

        public void SetSwatch(Color color, bool visible, Material material = null)
        {
            if (_swatch == null) return;

            if (!ReferenceEquals(_swatchMaterial, material))
            {
                _swatchMaterial = material;
                _swatch.material = material != null ? material : _defaultMaterial;
            }

            bool active = _swatch.gameObject.activeSelf;
            if (_swatchVisible == visible && active == visible && _swatchColor.Equals(color)) return;

            _swatchColor = color;
            _swatchVisible = visible;
            _swatch.color = color;
            _swatch.enabled = visible;

            if (active != visible) _swatch.gameObject.SetActive(visible);
        }

        public void SetIcon(Symbols symbol)
        {
            if (_icon == null || _iconSymbol == symbol) return;

            _iconSymbol = symbol;
            if (symbol == Symbols.None)
            {
                _icon.enabled = false;
                return;
            }

            SpriteIcons.Apply(_icon, symbol);
        }

        public void SetUiIcon(Symbols symbol)
        {
            if (_uiIcon == null || _uiIconSymbol == symbol) return;

            _uiIconSymbol = symbol;
            if (symbol == Symbols.None)
            {
                _uiIcon.enabled = false;
                return;
            }

            SpriteIcons.Apply(_uiIcon, symbol);
        }

        public void SetUnderText(string text)
        {
            if (_underText == null) return;

            string value = text ?? string.Empty;
            if (!string.Equals(_underLabel, value, StringComparison.Ordinal))
            {
                _underLabel = value;
                _underText.text = value;
            }

            bool visible = value.Length > 0;
            if (_underText.gameObject.activeSelf != visible)
                _underText.gameObject.SetActive(visible);
        }

        public void SetArrow(bool show, Color color)
        {
            if (show && _arrow == null) CreateArrow();
            if (_arrow == null) return;

            if (show)
            {
                PositionArrow();
                _arrow.color = color;
            }

            if (_arrow.gameObject.activeSelf != show)
                _arrow.gameObject.SetActive(show);
        }

        private void CreateArrow()
        {
            if (_swatch == null || _text == null) return;

            GameObject holder = new GameObject("Arrow", typeof(RectTransform));
            holder.transform.SetParent(_view.transform, false);

            _arrow = holder.AddComponent<Text>();
            _arrow.font = _text.font;
            _arrow.fontSize = _text.fontSize;
            _arrow.fontStyle = _text.fontStyle;
            _arrow.alignByGeometry = _text.alignByGeometry;
            _arrow.alignment = TextAnchor.MiddleCenter;
            _arrow.horizontalOverflow = HorizontalWrapMode.Overflow;
            _arrow.verticalOverflow = VerticalWrapMode.Overflow;
            _arrow.raycastTarget = false;
            _arrow.text = ArrowGlyph;
            _arrow.color = Color.white;

            RectTransform rect = _arrow.rectTransform;
            rect.sizeDelta = new Vector2(16f, 100f);
            rect.localScale = _text.transform.localScale;

            holder.SetActive(false);
        }

        private void PositionArrow()
        {
            RectTransform swatch = _swatch.rectTransform;
            RectTransform arrow = _arrow.rectTransform;

            arrow.anchorMin = swatch.anchorMin;
            arrow.anchorMax = swatch.anchorMax;
            arrow.pivot = swatch.pivot;
            arrow.localRotation = swatch.localRotation;

            float swatchHalf = swatch.sizeDelta.x * Mathf.Abs(swatch.localScale.x) * 0.5f;
            float arrowHalf = arrow.sizeDelta.x * Mathf.Abs(arrow.localScale.x) * 0.5f;

            Vector2 pos = swatch.anchoredPosition;
            pos.x -= swatchHalf + ArrowGap + arrowHalf;
            arrow.anchoredPosition = pos;
        }

        public void SetActive(bool active)
        {
            if (_visible == active) return;

            _visible = active;
            _view.SetActive(active);
        }
    }
}
