using Photon.Realtime;
using SpUtilities.Behaviours.Networking;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Behaviours
{
    internal class ExpandController : MonoBehaviour
    {
        private const float LookMaxDistance = 1.5f;
        private const float CloseDelay = 0.4f;
        private const float HoldTime = 0.12f;
        private const float AngleSmoothing = 16f;
        private const float OpenSpeed = 7.8f;
        private const float MinDistance = 0.0001f;

        private UiScaleDriver _driver;
        private Transform _root;
        private Transform _canvas;
        private Transform _planePage;
        private Text _planeHeader;
        private Camera _mainCamera;

        private bool _attached;
        private bool _missingCanvasLogged;
        private UiPlacement _appliedPlacement = (UiPlacement)(-1);
        private bool _isOpen;
        private float _scale;
        private bool _pendingHide;
        private float _smoothedAngle = 180f;
        private float _smoothedDist = 10f;
        private float _holdTimer;
        private float _closeTimer;

        public event Action<bool> OnStateChanged;

        public bool IsOpen => _isOpen;

        public bool IsMirror { get; private set; }

        internal MirrorInfo Mirror { get; set; }

        private bool _manuallyHidden;

        public bool IsManuallyHidden
        {
            get => _manuallyHidden;
            private set => _manuallyHidden = value;
        }

        public void SetManuallyHidden(bool hidden)
        {
            IsManuallyHidden = hidden;
            _holdTimer = 0f;

            if (_root == null) return;

            if (hidden && ModConfig.EffectivePlacement == UiPlacement.Camera)
            {
                _pendingHide = true;
                return;
            }

            _pendingHide = false;
            _root.gameObject.SetActive(!hidden);
        }

        public float DockDistance { get; private set; }

        public float FaceError { get; private set; }

        public void Initialize(GameObject uiObject)
        {
            if (uiObject == null) return;

            _root = uiObject.transform;
            _canvas = NameUtils.FindChildRecursive(_root, Constants.CanvasName);

            ResolvePlane();

            _driver = new UiScaleDriver();

            _driver.Add(NameUtils.FindChildRecursive(_root, Constants.RingName),
                Constants.RingClosedScale, Constants.RingOpenScale);

            foreach (string name in Constants.ExpandTargetNames)
                _driver.Add(NameUtils.FindChildRecursive(_root, name));

            _driver.Add(_canvas);

            UiUtils.RemoveColliders(uiObject);
            _driver.Apply(_scale);
        }

        public void SetOpen(bool open)
        {
            if (!IsMirror) return;
            _isOpen = open;
        }

        internal void InitializeMirror(GameObject uiObject, Transform forearm, MirrorInfo info, bool isOpen)
        {
            if (uiObject == null || forearm == null) return;

            Initialize(uiObject);

            IsMirror = true;
            Mirror = info;
            _isOpen = isOpen;
            _scale = isOpen ? 1f : 0f;

            _root.SetParent(forearm, false);
            _root.localScale = Constants.UiScale;
            _root.localPosition = Constants.UiLocalPosition;
            _root.localRotation = Quaternion.Euler(Constants.UiRotation);

            _driver.Apply(_scale);
        }

        public void Update()
        {
            if (_driver == null || _root == null) return;

            if (IsMirror)
            {
                _scale = Mathf.Lerp(_scale, _isOpen ? 1f : 0f, Time.deltaTime * OpenSpeed);
                _driver.Apply(_scale);
                return;
            }

            EnsurePlacement();

            bool looking = IsBeingLookedAt();
            if (looking != _isOpen)
            {
                _isOpen = looking;
                OnStateChanged?.Invoke(_isOpen);
            }

            _scale = Mathf.Lerp(_scale, looking ? 1f : 0f, Time.deltaTime * OpenSpeed);
            _driver.Apply(_scale, _pendingHide);

            if (_pendingHide && _scale <= 0.003f)
            {
                _pendingHide = false;
                _scale = 0f;
                _driver.Apply(_scale);
                _root.gameObject.SetActive(false);
            }
        }

        private bool IsBeingLookedAt()
        {
            if (IsManuallyHidden) return false;
            if (ModConfig.EffectivePlacement == UiPlacement.Camera) return true;
            if (_root == null) return false;

            Transform observer = GetObserver();
            if (observer == null) return false;

            Vector3 toTarget = _root.position - observer.position;
            float distance = toTarget.magnitude;
            if (distance <= MinDistance) return false;

            float angle = Vector3.Angle(observer.forward, toTarget / distance);
            _smoothedAngle = Mathf.Lerp(_smoothedAngle, angle, Time.deltaTime * AngleSmoothing);
            _smoothedDist = Mathf.Lerp(_smoothedDist, distance, Time.deltaTime * AngleSmoothing);

            if (_isOpen)
            {
                if (_smoothedDist <= LookMaxDistance && _smoothedAngle < ModConfig.LookCloseAngle)
                {
                    _closeTimer = 0f;
                    return true;
                }

                _closeTimer += Time.deltaTime;
                return _closeTimer >= CloseDelay;
            }

            _closeTimer = 0f;

            if (_smoothedDist <= LookMaxDistance && _smoothedAngle < ModConfig.LookOpenAngle)
                _holdTimer += Time.deltaTime;
            else
                _holdTimer = 0f;

            return _holdTimer >= HoldTime;
        }

        private Transform GetObserver()
        {
            Transform head = RigLocator.LocalHead;
            if (head != null) return head;

            if (_mainCamera == null)
                _mainCamera = Camera.main;

            return _mainCamera != null ? _mainCamera.transform : null;
        }

        private void EnsurePlacement()
        {
            if (_root == null) return;

            UiPlacement placement = ModConfig.EffectivePlacement;
            if (_attached && placement == _appliedPlacement)
            {
                if (placement == UiPlacement.Camera)
                {
                    Transform view = FindViewTransform();
                    if (view != null) ApplyCameraTransform(view);
                }

                return;
            }

            Transform parent = placement == UiPlacement.Camera ? FindViewTransform() : FindForearm();
            if (parent == null) return;

            _root.SetParent(parent, false);
            _root.localScale = placement == UiPlacement.Camera
                ? Constants.CameraUiScale
                : Constants.UiScale;

            if (placement == UiPlacement.Camera)
                ApplyCameraTransform(parent);
            else
                ApplyForearmTransform();

            _appliedPlacement = placement;
            _attached = true;

            if (placement == UiPlacement.Camera)
                Logging.Info($"UI docked to '{parent.name}'");
            else
                Logging.Info("UI docked to the left forearm");
        }

        public void Reattach()
        {
            _attached = false;
            _appliedPlacement = (UiPlacement)(-1);
            EnsurePlacement();
        }

        private static Transform FindForearm()
        {
            RigLocator.TryGetLocalLeftForearm(out Transform bone);
            return bone;
        }

        private Transform FindViewTransform()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            if (_mainCamera != null) return _mainCamera.transform;

            return GetObserver();
        }

        private void ApplyCameraTransform(Transform view)
        {
            ResolvePlane();

            float distance = ResolveDistance(view);

            _root.localPosition = new Vector3(
                ModConfig.CameraOffsetX,
                ModConfig.CameraOffsetY,
                distance);

            Quaternion spin = Quaternion.Euler(0f, ModConfig.CameraYaw, 0f);

            if (TryGetPageRotation(out Quaternion pageRotation))
            {
                Quaternion pageRelative = Quaternion.Inverse(_root.rotation) * pageRotation;
                _root.rotation = view.rotation * spin * Quaternion.Inverse(pageRelative);
            }
            else if (_canvas != null)
            {
                Quaternion canvasRelative = Quaternion.Inverse(_root.rotation) * _canvas.rotation;
                _root.rotation = view.rotation * spin * Quaternion.Inverse(canvasRelative);
            }
            else
            {
                _root.rotation = view.rotation * spin;

                if (!_missingCanvasLogged)
                {
                    _missingCanvasLogged = true;
                    Logging.Warning("UI has no Canvas, camera alignment only");
                }
            }

            DockDistance = distance;
            FaceError = Vector3.Angle(GetFaceNormal(), -view.forward);
        }

        private float ResolveDistance(Transform view)
        {
            float distance = Constants.CameraDockDistance;

            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(hit.distance - 0.02f, 0.15f);
            }

            return distance;
        }

        private void ResolvePlane()
        {
            Transform page = FindActivePage();
            if (page == null || page == _planePage) return;

            _planePage = page;
            _planeHeader = PageParts.FindHeader(page);
        }

        private Transform FindActivePage()
        {
            if (_canvas == null) return null;

            for (int i = 0; i < _canvas.childCount; i++)
            {
                Transform child = _canvas.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;

                if (NameUtils.FindChildRecursive(child, PageParts.HeaderName) != null)
                    return child;
            }

            return null;
        }

        private bool TryGetPageRotation(out Quaternion pageRotation)
        {
            pageRotation = default;

            if (_planeHeader == null) return false;

            pageRotation = _planeHeader.transform.rotation;
            return true;
        }

        private Vector3 GetFaceNormal()
        {
            if (TryGetPageRotation(out Quaternion pageRotation))
                return pageRotation * Vector3.back;

            return _canvas != null ? _canvas.forward : _root.forward;
        }

        private void ApplyForearmTransform()
        {
            _root.localPosition = Constants.UiLocalPosition;
            _root.localRotation = Quaternion.Euler(Constants.UiRotation);
        }
    }
}
