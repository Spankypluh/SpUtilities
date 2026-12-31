using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal sealed class PageView
    {
        private const string CursorMarker = "> ";
        private const string NoCursor = "  ";

        private static readonly Color SelectedSwatch = new Color(0.95f, 0.95f, 0.95f, 1f);
        private static readonly Color IdleSwatch = new Color(0.2f, 0.2f, 0.2f, 1f);

        private readonly Transform _grid;
        private readonly GameObject _template;
        private readonly List<PageLine> _lines = [];
        private readonly List<PersonRow> _rows = [];

        private readonly bool _ready;
        private int _cursor;

        public PageView(Transform pageRoot)
        {
            _grid = PageParts.FindGrid(pageRoot);
            _template = PageParts.FindTemplate(pageRoot);
            _ready = _grid != null && _template != null;

            if (_ready && _template.activeSelf)
                _template.SetActive(false);

            if (!_ready) return;

            VerticalLayoutGroup layout = _grid.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
                layout.reverseArrangement = false;
        }

        public bool IsReady => _ready;

        public int LineCount => _lines.Count;

        public void ShowArrow(int index, Color color)
        {
            if (!_ready) return;

            for (int i = 0; i < _rows.Count; i++)
                _rows[i].SetArrow(i == index, i == index ? color : Color.white);
        }

        public void HideArrow()
        {
            if (!_ready) return;

            for (int i = 0; i < _rows.Count; i++)
                _rows[i].SetArrow(false, Color.white);
        }

        public void SetLines(IReadOnlyList<PageLine> lines, bool keepCursor = false)
        {
            int previous = _cursor;

            _lines.Clear();
            if (lines != null)
            {
                for (int i = 0; i < lines.Count; i++)
                    _lines.Add(lines[i]);
            }

            _cursor = keepCursor ? previous : FirstSelectable();
            Refresh();
        }

        public void Refresh()
        {
            if (!_ready) return;

            SnapCursor();
            EnsureRows();

            for (int i = 0; i < _lines.Count; i++)
            {
                PageLine line = _lines[i];
                PersonRow row = _rows[i];
                bool selected = line.Selectable && i == _cursor;

                string text = BuildText(line, selected);
                bool showSwatch = GetSwatch(line, selected, out Color color, out Material material);

                row.SetText(text);
                row.SetTextVisible(text.Length > 0);
                row.SetSwatch(color, showSwatch, material);
                row.SetIcon(line.Icon?.Invoke() ?? Symbols.None);
                row.SetUiIcon(line.UiIcon?.Invoke() ?? Symbols.None);
                row.SetUnderText(line.UnderText?.Invoke() ?? string.Empty);
                row.SetActive(true);
            }

            for (int i = _lines.Count; i < _rows.Count; i++)
                _rows[i].SetActive(false);
        }

        public void RefreshIcons()
        {
            if (!_ready) return;

            int count = Math.Min(_lines.Count, _rows.Count);
            for (int i = 0; i < count; i++)
            {
                _rows[i].SetIcon(_lines[i].Icon?.Invoke() ?? Symbols.None);
                _rows[i].SetUiIcon(_lines[i].UiIcon?.Invoke() ?? Symbols.None);
            }
        }

        public void MoveCursor(int delta)
        {
            if (!_ready || delta == 0 || _lines.Count == 0) return;

            int next = _cursor;
            for (int step = 0; step < _lines.Count; step++)
            {
                next = Wrap(next + delta, _lines.Count);
                if (_lines[next].Selectable)
                {
                    _cursor = next;
                    Refresh();
                    return;
                }
            }
        }

        public bool Activate()
        {
            if (!_ready || _cursor < 0 || _cursor >= _lines.Count) return false;

            PageLine line = _lines[_cursor];
            if (line.OnPress == null) return false;

            line.OnPress();
            Refresh();
            return true;
        }

        private void EnsureRows()
        {
            while (_rows.Count < _lines.Count)
            {
                GameObject instance = UnityEngine.Object.Instantiate(_template, _grid);
                _rows.Add(new PersonRow(instance.transform));
            }
        }

        private void SnapCursor()
        {
            if (_lines.Count == 0)
            {
                _cursor = 0;
                return;
            }

            _cursor = Wrap(_cursor, _lines.Count);
            if (_lines[_cursor].Selectable) return;

            _cursor = FirstSelectable();
        }

        private int FirstSelectable()
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Selectable) return i;
            }

            return 0;
        }

        private static bool GetSwatch(PageLine line, bool selected, out Color color, out Material material)
        {
            material = line.SwatchMaterial?.Invoke();

            if (line.Swatch != null)
            {
                Color? value = line.Swatch();
                if (value.HasValue)
                {
                    color = value.Value;
                    return true;
                }

                color = Color.clear;
                return false;
            }

            if (line.Selectable)
            {
                color = selected ? SelectedSwatch : IdleSwatch;
                return true;
            }

            color = Color.clear;
            return false;
        }

        private static string BuildText(PageLine line, bool selected)
        {
            string prefix = !line.Selectable
                ? string.Empty
                : selected ? CursorMarker : NoCursor;

            string label = line.Label?.Invoke() ?? string.Empty;
            if (line.Value == null) return prefix + label;

            return $"{prefix}{label}   {line.Value()}";
        }

        private static int Wrap(int index, int count) => ((index % count) + count) % count;
    }
}
