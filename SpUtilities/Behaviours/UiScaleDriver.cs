using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal sealed class UiScaleDriver
    {
        private sealed class Entry
        {
            public readonly Transform Transform;
            public readonly Vector3 OpenScale;
            public readonly Vector3 ClosedScale;
            public readonly Vector3 OpenPosition;
            public readonly bool CollapsesToCenter;

            public Entry(Transform transform, Vector3 openScale, Vector3 closedScale, bool collapsesToCenter)
            {
                Transform = transform;
                OpenScale = openScale;
                ClosedScale = closedScale;
                OpenPosition = transform.localPosition;
                CollapsesToCenter = collapsesToCenter;
            }
        }

        private readonly List<Entry> _entries = [];

        private Vector3 _centerSum;
        private int _centerCount;
        private float _lastScale = float.NegativeInfinity;
        private bool _lastCollapse;

        private Vector3 Center => _centerCount == 0 ? Vector3.zero : _centerSum / _centerCount;

        public void Add(Transform transform, Vector3? closedScale = null, Vector3? openScale = null, bool collapsesToCenter = true)
        {
            if (transform == null) return;

            Entry entry = new Entry(
                transform,
                openScale ?? transform.localScale,
                closedScale ?? Vector3.zero,
                collapsesToCenter);

            _entries.Add(entry);
            transform.localScale = entry.ClosedScale;

            if (collapsesToCenter)
            {
                _centerSum += entry.OpenPosition;
                _centerCount++;
            }

            _lastScale = float.NegativeInfinity;
        }

        public bool Apply(float scale, bool collapseAll = false)
        {
            if (scale.Equals(_lastScale) && collapseAll == _lastCollapse) return false;
            _lastScale = scale;
            _lastCollapse = collapseAll;

            float eased = Mathf.SmoothStep(0f, 1f, scale);
            Vector3 center = Center;

            foreach (Entry entry in _entries)
            {
                if (entry.Transform == null) continue;

                Vector3 closed = collapseAll ? Vector3.zero : entry.ClosedScale;
                entry.Transform.localScale = Vector3.Lerp(closed, entry.OpenScale, eased);
                if (entry.CollapsesToCenter)
                    entry.Transform.localPosition = Vector3.Lerp(center, entry.OpenPosition, eased);
            }

            return true;
        }
    }
}
