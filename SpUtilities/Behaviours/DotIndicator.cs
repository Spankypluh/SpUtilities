using SpUtilities.Tools;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal class DotIndicator : MonoBehaviour
    {
        private const float ActiveScale = 1.45f;
        private const float PopStartScale = 0.55f;
        private const float Stiffness = 420f;
        private const float Damping = 15f;
        private const float ColorSpeed = 12f;
        private const float BreathSpeed = 4f;
        private const float BreathAmount = 0.05f;
        private const float DimFloor = 0.5f;

        private static readonly Color ActiveColor = Color.white;
        private static readonly Color IdleColor = new Color(DimFloor, DimFloor, DimFloor, 1f);

        private readonly List<Transform> _dots = [];
        private readonly List<Renderer> _renderers = [];
        private readonly List<Vector3> _baseScales = [];
        private readonly List<float> _scales = [];
        private readonly List<float> _velocities = [];

        private BaseHandler _pages;
        private int _lastPage = -1;

        public void Initialize(GameObject uiObject, BaseHandler pages)
        {
            _pages = pages;
            if (uiObject == null) return;

            Transform container = NameUtils.FindChildRecursive(uiObject.transform, "Dots");
            if (container == null)
            {
                Logging.Warning("no 'Dots' group under the UI, page dots won't update");
                return;
            }

            List<Transform> ordered = [];
            for (int i = 0; i < container.childCount; i++)
                ordered.Add(container.GetChild(i));

            for (int i = 1; i < ordered.Count; i++)
            {
                Transform key = ordered[i];
                int keyValue = DotSortKey(key);
                int j = i - 1;
                while (j >= 0 && DotSortKey(ordered[j]) > keyValue)
                {
                    ordered[j + 1] = ordered[j];
                    j--;
                }

                ordered[j + 1] = key;
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                Transform dot = ordered[i];
                _dots.Add(dot);
                _renderers.Add(dot.GetComponent<Renderer>() ?? dot.GetComponentInChildren<Renderer>());
                _baseScales.Add(dot.localScale);
                _scales.Add(1f);
                _velocities.Add(0f);
            }

            SyncVisibility();

            _lastPage = _pages != null ? _pages.CurrentPage : 0;
            ApplyImmediate(_lastPage);
        }

        public void Update()
        {
            if (_dots.Count == 0 || _pages == null) return;

            int page = _pages.CurrentPage;
            if (page != _lastPage)
            {
                _lastPage = page;
                if (page >= 0 && page < _scales.Count)
                {
                    _scales[page] = PopStartScale;
                    _velocities[page] = 0f;
                }
            }

            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            float decay = Mathf.Exp(-Damping * dt);
            float breath = Mathf.Sin(Time.unscaledTime * BreathSpeed) * BreathAmount;

            for (int i = 0; i < _dots.Count; i++)
            {
                Transform dot = _dots[i];
                if (dot == null || !dot.gameObject.activeSelf) continue;

                bool active = i == _lastPage;
                float target = active ? ActiveScale + breath : 1f;

                float velocity = _velocities[i];
                velocity += (target - _scales[i]) * Stiffness * dt;
                velocity *= decay;
                _velocities[i] = velocity;

                _scales[i] += velocity * dt;
                dot.localScale = _baseScales[i] * _scales[i];

                Tint(dot, i, active, dt);
            }
        }

        private void Tint(Transform dot, int index, bool active, float dt)
        {
            Renderer renderer = _renderers[index];
            if (renderer == null) return;

            Color current = renderer.material.color;
            Color target = active ? ActiveColor : IdleColor;
            float blend = 1f - Mathf.Exp(-ColorSpeed * dt);

            renderer.material.color = Color.Lerp(current, target, blend);
        }

        private void ApplyImmediate(int page)
        {
            float breath = Mathf.Sin(Time.unscaledTime * BreathSpeed) * BreathAmount;

            for (int i = 0; i < _dots.Count; i++)
            {
                Transform dot = _dots[i];
                if (dot == null) continue;

                bool active = i == page;
                _scales[i] = active ? ActiveScale + breath : 1f;
                _velocities[i] = 0f;
                dot.localScale = _baseScales[i] * _scales[i];

                Renderer renderer = _renderers[i];
                if (renderer != null)
                    renderer.material.color = active ? ActiveColor : IdleColor;
            }
        }

        private static int DotSortKey(Transform dot)
        {
            string name = dot.name;
            int start = name.Length;
            while (start > 0 && char.IsDigit(name[start - 1]))
                start--;

            if (start == name.Length) return 0;

            return int.TryParse(name.Substring(start), out int number) ? number : 0;
        }

        private void SyncVisibility()
        {
            int pages = _pages != null ? _pages.PageCount : _dots.Count;

            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i] == null) continue;

                bool needed = i < pages || pages <= 0;
                if (_dots[i].gameObject.activeSelf != needed)
                    _dots[i].gameObject.SetActive(needed);
            }
        }
    }
}
