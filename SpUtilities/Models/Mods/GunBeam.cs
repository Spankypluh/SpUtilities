using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Models.Mods
{
    internal sealed class GunBeam
    {
        private const int RingSegments = 32;
        private const float EndSmoothing = 22f;
        private const float BurstDuration = 0.4f;
        private const float PulsePeriod = 1.15f;
        private const float PulseSpan = 0.16f;

        private readonly GameObject _root;
        private readonly List<Material> _materials = [];
        private readonly bool _simple;

        private readonly LineRenderer _glowFar;
        private readonly LineRenderer _glowMid;
        private readonly LineRenderer _glowNear;
        private readonly LineRenderer _core;
        private readonly LineRenderer _hot;
        private readonly LineRenderer _pulseA;
        private readonly LineRenderer _pulseB;
        private readonly LineRenderer _muzzle;
        private readonly LineRenderer _ringOuter;
        private readonly LineRenderer _ringInner;
        private readonly LineRenderer _centerDot;
        private readonly LineRenderer _landRing;
        private readonly LineRenderer _landPost;
        private readonly LineRenderer _landDot;
        private readonly LineRenderer _burst;

        private Vector3 _smoothEnd;
        private bool _seeded;

        private float _burstTime = -100f;
        private Vector3 _burstPoint;
        private Vector3 _burstNormal = Vector3.up;
        private Color _burstColor = Color.white;
        private float _burstScale = 1f;

        public bool Valid { get; }

        public GunBeam(string name, bool simple = false)
        {
            Material shared = EspMaterial();
            if (shared == null) return;

            _simple = simple;
            _root = new GameObject(name);

            _glowFar = CreateLine("glowFar", 0);
            _glowMid = CreateLine("glowMid", 1);
            _glowNear = CreateLine("glowNear", 2);
            _core = CreateLine("core", 3);
            _hot = CreateLine("hot", 4);
            _pulseA = CreateLine("pulseA", 5);
            _pulseB = CreateLine("pulseB", 6);
            _muzzle = CreateLine("muzzle", 7);
            _ringOuter = CreateRing("ringOuter", 8);
            _ringInner = CreateRing("ringInner", 9);
            _centerDot = CreateRing("centerDot", 10);
            _landRing = CreateRing("landRing", 11);
            _landPost = CreateLine("landPost", 12);
            _landDot = CreateLine("landDot", 13);
            _burst = CreateRing("burst", 14);

            Valid = true;
        }

        private LineRenderer CreateLine(string childName, int order)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(_root.transform, false);

            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = false;
            line.positionCount = 2;
            line.sharedMaterial = MakeMaterial(order);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;

            return line;
        }

        private LineRenderer CreateRing(string childName, int order)
        {
            LineRenderer line = CreateLine(childName, order);
            line.loop = true;
            line.positionCount = RingSegments;
            return line;
        }

        private Material MakeMaterial(int order)
        {
            Material material = new Material(EspMaterial());
            material.renderQueue = 3996 + order;
            _materials.Add(material);
            return material;
        }

        public void Update(Vector3 origin, Vector3 end, Color color, float width, float scale, bool showReticle, bool showLanding, Vector3 landingNormal)
        {
            if (!Valid) return;

            if (!_seeded)
            {
                _smoothEnd = end;
                _seeded = true;
            }

            _smoothEnd = Vector3.Lerp(_smoothEnd, end, 1f - Mathf.Exp(-EndSmoothing * Time.deltaTime));
            Vector3 tip = _smoothEnd;

            float coreWidth = width * scale;

            if (_simple)
            {
                SetBeam(_core, origin, tip, coreWidth, coreWidth * 0.55f, Fade(color, 0.95f), Fade(color, 0.6f));
                return;
            }

            SetBeam(_glowFar, origin, tip, coreWidth * 6f, coreWidth * 4f, Fade(color, 0.05f), Fade(color, 0.03f));
            SetBeam(_glowMid, origin, tip, coreWidth * 3.4f, coreWidth * 2.2f, Fade(color, 0.12f), Fade(color, 0.08f));
            SetBeam(_glowNear, origin, tip, coreWidth * 1.9f, coreWidth * 1.2f, Fade(color, 0.3f), Fade(color, 0.2f));
            SetBeam(_core, origin, tip, coreWidth, coreWidth * 0.6f, Fade(color, 1f), Fade(color, 0.75f));

            Color hotColor = Color.Lerp(color, Color.white, 0.75f);
            SetBeam(_hot, origin, tip, coreWidth * 0.45f, coreWidth * 0.25f, Fade(hotColor, 1f), Fade(hotColor, 0.9f));

            float beamLength = Vector3.Distance(origin, tip);
            if (beamLength > 0.05f)
            {
                AddPulse(_pulseA, origin, tip, color, 0f);
                AddPulse(_pulseB, origin, tip, color, 0.5f);
            }
            else
            {
                _pulseA.enabled = false;
                _pulseB.enabled = false;
            }

            Camera camera = CameraForBeam();
            Vector3 right = camera != null ? camera.transform.right : Vector3.right;
            Vector3 camUp = camera != null ? camera.transform.up : Vector3.up;

            UpdateCircle(_muzzle, origin, right, camUp, 0.035f * scale, 0.012f * scale, Fade(color, 0.55f));

            if (showReticle) UpdateReticle(tip, color, scale, right, camUp);
            else
            {
                _ringOuter.enabled = false;
                _ringInner.enabled = false;
                _centerDot.enabled = false;
            }

            if (showLanding) UpdateLanding(tip, landingNormal, color, scale);
            else
            {
                _landRing.enabled = false;
                _landPost.enabled = false;
                _landDot.enabled = false;
            }

            UpdateBurst(scale, right, camUp);
        }

        public void Burst(Vector3 point, Color color, float scale)
        {
            if (_simple) return;

            _burstTime = Time.time;
            _burstPoint = point;
            _burstColor = color;
            _burstScale = scale;
        }

        private static Camera CameraForBeam()
        {
            GTPlayer player = GTPlayer.Instance;
            return player != null ? player.mainCamera : null;
        }

        private static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void SetBeam(LineRenderer line, Vector3 a, Vector3 b, float startWidth, float endWidth, Color start, Color end)
        {
            line.enabled = true;
            line.startWidth = startWidth;
            line.endWidth = endWidth;
            line.startColor = start;
            line.endColor = end;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
        }

        private void AddPulse(LineRenderer line, Vector3 origin, Vector3 tip, Color color, float phase)
        {
            float cycle = (Time.time / PulsePeriod + phase) % 1f;
            float t = Mathf.Clamp01(cycle / PulseSpan);
            float fade = Mathf.Sin(t * Mathf.PI);

            Vector3 head = Vector3.Lerp(origin, tip, cycle);
            Vector3 tail = Vector3.Lerp(origin, tip, Mathf.Max(0f, cycle - 0.1f));

            Color pulseColor = Color.Lerp(color, Color.white, 0.5f);
            SetBeam(line, tail, head, 0.02f, 0.01f, Fade(pulseColor, 0.85f * fade), Fade(pulseColor, 0.2f * fade));
        }

        private void UpdateReticle(Vector3 center, Color color, float scale, Vector3 right, Vector3 camUp)
        {
            float time = Time.time;
            float outerRadius = 0.11f * scale * (1f + Mathf.Sin(time * 4.5f) * 0.06f);
            float innerRadius = 0.065f * scale;

            float outerSpin = time * 1.4f;
            float innerSpin = -time * 2.2f;

            UpdateCircle(_ringOuter, center, right, camUp, outerRadius, 0.011f * scale, Fade(color, 0.9f), outerSpin, 0.72f);
            UpdateCircle(_ringInner, center, right, camUp, innerRadius, 0.009f * scale, Fade(color, 0.7f), innerSpin, 0.55f);
            UpdateCircle(_centerDot, center, right, camUp, 0.018f * scale, 0.02f * scale, Fade(Color.Lerp(color, Color.white, 0.8f), 1f));
        }

        private void UpdateLanding(Vector3 point, Vector3 normal, Color color, float scale)
        {
            if (normal.sqrMagnitude < 0.0001f) normal = Vector3.up;
            normal.Normalize();

            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.Cross(normal, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(normal, tangent);

            float time = Time.time;
            float pulse = 1f + Mathf.Sin(time * 5f) * 0.08f;
            float radius = 0.14f * scale * pulse;

            Vector3 surfacePoint = point + normal * 0.005f;
            UpdateCircle(_landRing, surfacePoint, tangent, bitangent, radius, 0.013f * scale, Fade(color, 0.95f));

            Vector3 postTop = point + normal * 0.35f * scale;
            Color postColor = Fade(color, 0.55f);
            SetBeam(_landPost, point, postTop, 0.012f * scale, 0.004f * scale, postColor, Fade(color, 0.1f));

            Color centerColor = Fade(Color.Lerp(color, Color.white, 0.8f), 1f);
            SetBeam(_landDot, surfacePoint - tangent * 0.025f * scale, surfacePoint + tangent * 0.025f * scale,
                0.02f * scale, 0.02f * scale, centerColor, centerColor);
        }

        private void UpdateCircle(LineRenderer ring, Vector3 center, Vector3 right, Vector3 up, float radius, float width, Color color, float spin = 0f, float arc = 1f)
        {
            int count = Mathf.Max(3, Mathf.RoundToInt(RingSegments * arc));
            ring.enabled = true;
            ring.loop = arc >= 1f;
            ring.positionCount = count;
            ring.startWidth = width;
            ring.endWidth = width;
            ring.startColor = color;
            ring.endColor = color;

            float span = Mathf.PI * 2f * arc;
            for (int i = 0; i < count; i++)
            {
                float angle = spin + (count == 1 ? 0f : span * i / (count - (arc >= 1f ? 0 : 1)));
                Vector3 offset = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
                ring.SetPosition(i, center + offset);
            }
        }

        private void UpdateBurst(float scale, Vector3 right, Vector3 up)
        {
            float elapsed = Time.time - _burstTime;
            if (elapsed < 0f || elapsed > BurstDuration)
            {
                _burst.enabled = false;
                return;
            }

            float t = elapsed / BurstDuration;
            float radius = Mathf.Lerp(0.04f, 0.32f, t) * scale * _burstScale;
            Color burstColor = Fade(_burstColor, (1f - t) * 0.9f);
            UpdateCircle(_burst, _burstPoint, right, up, radius, 0.016f * scale * (1f - t * 0.5f), burstColor);
        }

        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root);
            for (int i = 0; i < _materials.Count; i++)
            {
                if (_materials[i] != null) Object.Destroy(_materials[i]);
            }
            _materials.Clear();
        }
    }
}
