using GorillaLocomotion;
using Object = UnityEngine.Object;
using SpUtilities.Models.Mods;
using SpUtilities.Tools;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Mods
{
    [SpMod("Button Gun", Order = 70)]
    internal static class ButtonGun
    {
        private const float ButtonGunRange = 60f;

        private const float DotAirDistance = 5f;

        private const int DotSegments = 40;

        private const float DotAngularRadius = 0.015f;

        private const float DotMinRadius = 0.015f;

        private const float DotMaxRadius = 0.4f;

        private const int MaxRayHits = 64;

        private const int MaxCachedColliders = 2048;

        private static readonly Color DotIdleColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        private static readonly Color DotReadyColor = new Color(0.3f, 0.88f, 0.48f, 1f);

        private static readonly PressDetector _press = new();

        private static readonly Dictionary<Type, MethodInfo> _clickCache = [];

        private static readonly Dictionary<Collider, Component> _targetCache = [];

        private static readonly RaycastHit[] _hits = new RaycastHit[MaxRayHits];

        private static GameObject _dot;

        private static Material _dotMaterial;

        private static Mesh _dotMesh;

        private static bool _dotColorSet;

        private static Color _dotColor;

        private static bool _dotFailed;

        private static void Disable()
        {
            DestroyDot();
            _press.Release();
            _targetCache.Clear();
        }

        private static void Tick(bool uiOpen)
        {
            bool armed = !uiOpen && ModInput.ButtonGunHeld;

            if (!armed)
            {
                DestroyDot();
                return;
            }

            Transform aim = GunAimTransform(false);
            if (aim == null)
            {
                DestroyDot();
                return;
            }

            Vector3 origin = aim.position;
            Vector3 forward = aim.forward;

            Component target = null;
            float targetDistance = float.MaxValue;
            Vector3 targetPoint = origin;

            bool onSurface = false;
            float surfaceDistance = float.MaxValue;
            Vector3 surfacePoint = origin;

            int hitCount = Physics.RaycastNonAlloc(origin, forward, _hits, ButtonGunRange,
                TagGunSurfaceMask(), QueryTriggerInteraction.Collide);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hits[i];
                Collider collider = hit.collider;
                if (collider == null) continue;

                if (hit.distance < targetDistance)
                {
                    Component found = FindTarget(collider);
                    if (found != null)
                    {
                        target = found;
                        targetDistance = hit.distance;
                        targetPoint = hit.point;
                    }
                }

                if (hit.distance < surfaceDistance && collider.GetComponent<Renderer>() != null)
                {
                    onSurface = true;
                    surfaceDistance = hit.distance;
                    surfacePoint = hit.point;
                }
            }

            Vector3 point;
            Color color;
            Component pressTarget = null;

            if (target != null && targetDistance <= surfaceDistance)
            {
                point = targetPoint;
                color = DotReadyColor;
                pressTarget = target;
            }
            else if (onSurface)
            {
                point = surfacePoint;
                color = DotIdleColor;
            }
            else
            {
                point = origin + forward * DotAirDistance;
                color = DotIdleColor;
            }

            ShowDot(point, Vector3.Distance(origin, point), color, forward);

            if (!_press.Pressed(ModInput.ButtonGunPress) || pressTarget == null) return;

            PressTarget(pressTarget);
        }

        private static Component FindTarget(Collider collider)
        {
            if (collider == null) return null;

            if (_targetCache.TryGetValue(collider, out Component cached)) return cached;

            Component resolved = ResolveTarget(collider);

            if (_targetCache.Count >= MaxCachedColliders) _targetCache.Clear();
            _targetCache[collider] = resolved;

            return resolved;
        }

        private static Component ResolveTarget(Collider collider)
        {
            IClickable clickable = collider.GetComponentInParent<IClickable>();
            if (clickable != null) return clickable as Component;

            GorillaPhysicalButton physical = collider.GetComponentInParent<GorillaPhysicalButton>();
            if (physical != null) return physical;

            MonoBehaviour[] parents = collider.GetComponentsInParent<MonoBehaviour>();
            for (int i = 0; i < parents.Length; i++)
            {
                MonoBehaviour behaviour = parents[i];
                if (behaviour != null && ClickMethod(behaviour.GetType()) != null) return behaviour;
            }

            return null;
        }

        private static void PressTarget(Component target)
        {
            string typeName = target.GetType().Name;

            if (target is IClickable clickable)
            {
                clickable.Click(false);
            }
            else if (target is GorillaPhysicalButton physical)
            {
                if (physical.canToggleOn || physical.canToggleOff)
                    physical.SetButtonState(!physical.isOn);
                else
                {
                    physical.onPressButtonOn?.Invoke();
                    physical.ButtonPressedOn();
                }
            }
            else
            {
                MethodInfo method = ClickMethod(target.GetType());
                if (method == null) return;

                method.Invoke(target, new object[] { false });
            }

            Logging.Info($"[BTN] press {typeName}");
        }

        private static MethodInfo ClickMethod(Type type)
        {
            if (_clickCache.TryGetValue(type, out MethodInfo cached)) return cached;

            MethodInfo method = type.GetMethod(
                "Click",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new Type[] { typeof(bool) },
                null);

            _clickCache[type] = method;
            return method;
        }

        private static void ShowDot(Vector3 point, float distance, Color color, Vector3 forward)
        {
            if (_dot == null)
            {
                if (_dotFailed) return;

                Material shared = EspMaterial();
                if (shared == null)
                {
                    _dotFailed = true;
                    return;
                }

                _dotMesh = BuildDotMesh();
                _dotMaterial = new Material(shared);
                _dotMaterial.renderQueue = 4000;

                _dot = new GameObject("SpButtonDot");
                MeshFilter filter = _dot.AddComponent<MeshFilter>();
                filter.sharedMesh = _dotMesh;

                MeshRenderer renderer = _dot.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _dotMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                _dotColorSet = false;
            }

            Camera camera = GTPlayer.Instance != null ? GTPlayer.Instance.mainCamera : null;

            _dot.transform.position = point;
            _dot.transform.rotation = camera != null ? camera.transform.rotation : Quaternion.LookRotation(forward);

            float scale = LocalScale();
            float radius = Mathf.Clamp(distance * DotAngularRadius, DotMinRadius * scale, DotMaxRadius * scale);
            _dot.transform.localScale = new Vector3(radius, radius, radius);

            if (!_dotColorSet || !SameColor(_dotColor, color))
            {
                _dotColorSet = true;
                _dotColor = color;
                _dotMaterial.SetColor("_Color", color);
            }
        }

        private static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.001f &&
            Mathf.Abs(a.g - b.g) < 0.001f &&
            Mathf.Abs(a.b - b.b) < 0.001f &&
            Mathf.Abs(a.a - b.a) < 0.001f;

        private static Mesh BuildDotMesh()
        {
            Vector3[] vertices = new Vector3[DotSegments + 1];
            Vector2[] uvs = new Vector2[DotSegments + 1];
            int[] triangles = new int[DotSegments * 3];

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < DotSegments; i++)
            {
                float angle = Mathf.PI * 2f * i / DotSegments;
                float x = Mathf.Cos(angle);
                float y = Mathf.Sin(angle);

                vertices[i + 1] = new Vector3(x, y, 0f);
                uvs[i + 1] = new Vector2(x * 0.5f + 0.5f, y * 0.5f + 0.5f);

                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % DotSegments + 1;
            }

            Mesh mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void DestroyDot()
        {
            if (_dot == null) return;

            Object.Destroy(_dot);
            Object.Destroy(_dotMesh);
            Object.Destroy(_dotMaterial);

            _dot = null;
            _dotMesh = null;
            _dotMaterial = null;
            _dotColorSet = false;
        }
    }
}
