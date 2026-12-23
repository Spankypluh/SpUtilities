using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Tools;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace SpUtilities.Pages
{
    internal class MediaPage : MonoBehaviour, IUIPage
    {
        private const float RefreshInterval = 0.5f;
        private const float FillSmoothDuration = 0.12f;
        private const float PendingPlaybackDuration = 1.25f;
        private const float MinFitScale = 0.5f;

        private readonly PressDetector _nextPress = new();
        private readonly PressDetector _prevPress = new();

        private ExpandController _expand;
        private bool _ready;
        private float _timer;

        private Transform _songName;
        private Transform _artist;
        private Transform _time;
        private Transform _length;
        private Transform _volumeText;
        private Transform _timeline;
        private Transform _fill;
        private RectTransform _fillRect;
        private Transform _playIcon;
        private Transform _pauseIcon;

        private float _fillRatio;
        private float _fillVelocity;
        private Vector3 _fillBaseScale;
        private bool _fillPinned;

        private int _lastPositionSecond = -1;
        private int _lastLengthSecond = -1;
        private bool? _pendingIsPlaying;
        private float _pendingPlaybackExpiry;

        private string _lastTitle;
        private string _lastArtist;
        private Vector3 _songBaseScale;
        private Vector3 _artistBaseScale;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;

            _songName = Find("Song Name");
            _artist = Find("Artist");
            _time = Find("Time");
            _length = Find("Song Length");
            _volumeText = Find("Volume");
            _timeline = Find("Timeline");
            _fill = _timeline != null ? NameUtils.FindChildRecursive(_timeline, "Fill") : null;

            Transform playPause = Find("PlayPause");
            _playIcon = playPause != null ? NameUtils.FindChildRecursive(playPause, "Play") : null;
            _pauseIcon = playPause != null ? NameUtils.FindChildRecursive(playPause, "Pause") : null;

            ApplyFit(_songName);
            ApplyFit(_artist);

            if (_volumeText != null)
                _volumeText.gameObject.SetActive(false);

            _fillRect = _fill as RectTransform;
            _fillBaseScale = _fill != null ? _fill.localScale : Vector3.one;
            if (Mathf.Abs(_fillBaseScale.x) < 0.0001f)
                _fillBaseScale.x = 1f;

            _ready = _songName != null || _artist != null || _timeline != null || playPause != null;
            if (!_ready)
            {
                Logging.Warning("'Media' page is missing Song Name, Artist, Timeline, PlayPause");
                return;
            }

            Refresh(CurrentSession());
        }

        private MediaBridge.Session CurrentSession()
        {
            if (_expand != null && _expand.IsMirror)
                return _expand.Mirror?.Media;

            MediaBridge.Instance?.EnsureStarted();
            return MediaBridge.Instance?.GetFocusedSession();
        }

        public void OnEnable()
        {
            _lastPositionSecond = -1;
            _lastLengthSecond = -1;
        }

        public void Update()
        {
            if (!_ready) return;

            HandleButtons();

            MediaBridge.Session session = CurrentSession();
            if (session != null)
                PredictPosition(session);

            UpdateTimeline(session);
            UpdatePlayPauseIcon(session);

            _timer += Time.unscaledDeltaTime;
            if (_timer < RefreshInterval) return;

            _timer = 0f;
            Refresh(session);
        }

        public void Move(int delta)
        {
            if (ControllerInput.PhysicalGripHeld(XRNode.RightHand) ||
                ControllerInput.PhysicalGripHeld(XRNode.LeftHand))
                return;

            if (delta > 0)
                MediaBridge.Instance?.SendCommand("Next");
            else if (delta < 0)
                MediaBridge.Instance?.SendCommand("Previous");
        }

        public void Activate() => TogglePlayPause();

        private void HandleButtons()
        {
            if (_expand == null || _expand.IsMirror || !_expand.IsOpen || MessageMenu.Blocked)
            {
                _nextPress.Release();
                _prevPress.Release();
                return;
            }

            if (_nextPress.Pressed(ControllerInput.SecondaryHeld(XRNode.RightHand)))
                MediaBridge.Instance?.SendCommand("Next");

            if (_prevPress.Pressed(ControllerInput.PrimaryHeld(XRNode.RightHand)))
                MediaBridge.Instance?.SendCommand("Previous");
        }

        private void TogglePlayPause()
        {
            MediaBridge.Session session = MediaBridge.Instance?.GetFocusedSession();
            bool isPlaying = session != null &&
                string.Equals(session.PlaybackStatus, "Playing", StringComparison.OrdinalIgnoreCase);

            _pendingIsPlaying = !isPlaying;
            _pendingPlaybackExpiry = Time.unscaledTime + PendingPlaybackDuration;

            MediaBridge.Instance?.SendCommand("PlayPause");
        }

        private void TryPinFillLeft()
        {
            if (_fillPinned || _fillRect == null) return;

            Transform parent = _fillRect.parent;
            if (parent == null)
            {
                _fillPinned = true;
                return;
            }

            Rect beforeRect = _fillRect.rect;
            Vector3 before = parent.InverseTransformPoint(
                _fillRect.TransformPoint(new Vector3(beforeRect.xMin, beforeRect.center.y, 0f)));

            _fillRect.pivot = new Vector2(0f, _fillRect.pivot.y);

            Rect afterRect = _fillRect.rect;
            Vector3 after = parent.InverseTransformPoint(
                _fillRect.TransformPoint(new Vector3(afterRect.xMin, afterRect.center.y, 0f)));

            Vector3 local = _fillRect.localPosition;
            local += before - after;
            _fillRect.localPosition = local;

            _fillPinned = true;
        }

        private static void PredictPosition(MediaBridge.Session session)
        {
            if (!string.Equals(session.PlaybackStatus, "Playing", StringComparison.OrdinalIgnoreCase))
                return;

            if (session.EndTime > 0.0)
                session.Position = Math.Min(session.EndTime, session.Position + Time.unscaledDeltaTime);
            else
                session.Position += Time.unscaledDeltaTime;
        }

        private void UpdateTimeline(MediaBridge.Session session)
        {
            if (_fill != null)
            {
                float target = 0f;
                if (session != null && session.EndTime > 0.0)
                    target = Mathf.Clamp01((float)(session.Position / session.EndTime));

                _fillRatio = Mathf.SmoothDamp(_fillRatio, target, ref _fillVelocity, FillSmoothDuration,
                    Mathf.Infinity, Time.unscaledDeltaTime);

                TryPinFillLeft();

                Vector3 scale = _fillBaseScale;
                scale.x = _fillBaseScale.x * Mathf.Clamp01(_fillRatio);
                _fill.localScale = scale;
            }

            if (session != null && session.EndTime > 0.0)
            {
                int positionSecond = (int)Math.Max(0.0, session.Position);
                int lengthSecond = (int)Math.Max(0.0, session.EndTime);

                if (positionSecond != _lastPositionSecond)
                {
                    _lastPositionSecond = positionSecond;
                    SetText(_time, FormatTime(positionSecond));
                }

                if (lengthSecond != _lastLengthSecond)
                {
                    _lastLengthSecond = lengthSecond;
                    SetText(_length, FormatTime(lengthSecond));
                }
            }
            else if (_lastPositionSecond != -1)
            {
                _lastPositionSecond = -1;
                _lastLengthSecond = -1;
                SetText(_time, "--:--");
                SetText(_length, "--:--");
            }
        }

        private void UpdatePlayPauseIcon(MediaBridge.Session session)
        {
            if (_playIcon == null && _pauseIcon == null) return;

            bool isPlaying;
            if (_pendingIsPlaying.HasValue && Time.unscaledTime <= _pendingPlaybackExpiry)
            {
                isPlaying = _pendingIsPlaying.Value;
            }
            else
            {
                if (_pendingIsPlaying.HasValue)
                    _pendingIsPlaying = null;

                isPlaying = session != null &&
                    string.Equals(session.PlaybackStatus, "Playing", StringComparison.OrdinalIgnoreCase);
            }

            if (_playIcon != null && _playIcon.gameObject.activeSelf == isPlaying)
                _playIcon.gameObject.SetActive(!isPlaying);

            if (_pauseIcon != null && _pauseIcon.gameObject.activeSelf != isPlaying)
                _pauseIcon.gameObject.SetActive(isPlaying);
        }

        private void Refresh(MediaBridge.Session session)
        {
            if (!_ready) return;

            string title = "Nothing playing";
            string artist = "-";
            if (session != null)
            {
                title = string.IsNullOrWhiteSpace(session.Title) ? "Unknown track" : session.Title;
                artist = string.IsNullOrWhiteSpace(session.Artist) ? "-" : session.Artist;
            }

            SetFittedText(_songName, title, ref _lastTitle, ref _songBaseScale);
            SetFittedText(_artist, artist, ref _lastArtist, ref _artistBaseScale);
        }

        private static string FormatTime(int totalSeconds) =>
            TimeSpan.FromSeconds(totalSeconds).ToString("mm\\:ss");

        private Transform Find(string childName) =>
            NameUtils.FindChildRecursive(transform, childName);

        private static void ApplyFit(Transform node)
        {
            if (node == null) return;

            Text legacy = node.GetComponent<Text>() ?? node.GetComponentInChildren<Text>(true);
            if (legacy != null)
            {
                legacy.resizeTextForBestFit = false;
                legacy.verticalOverflow = VerticalWrapMode.Overflow;
                return;
            }

            TextMeshProUGUI tmp = node.GetComponent<TextMeshProUGUI>()
                ?? node.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.enableAutoSizing = false;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        private static void SetFittedText(Transform node, string value, ref string lastRaw, ref Vector3 baseScale)
        {
            if (value == null || string.Equals(value, lastRaw, StringComparison.Ordinal)) return;
            lastRaw = value;

            if (node == null) return;

            Text legacy = node.GetComponent<Text>() ?? node.GetComponentInChildren<Text>(true);
            if (legacy == null)
            {
                SetText(node, value);
                return;
            }

            RectTransform rt = legacy.rectTransform;
            Rect rect = rt.rect;
            if (rect.width <= 1f)
            {
                legacy.text = value;
                return;
            }

            if (baseScale == Vector3.zero) baseScale = rt.localScale;

            float measured = MeasureWidth(legacy, value);
            if (measured <= 0f)
            {
                legacy.text = value;
                return;
            }

            float mul = measured > rect.width ? rect.width / measured : 1f;
            string fitted = value;

            if (mul < MinFitScale)
            {
                mul = MinFitScale;
                float allowed = rect.width / mul;
                while (fitted.Length > 1)
                {
                    string trimmed = fitted.Substring(0, fitted.Length - 1) + "...";
                    if (MeasureWidth(legacy, trimmed) <= allowed)
                    {
                        fitted = trimmed;
                        break;
                    }

                    fitted = fitted.Substring(0, fitted.Length - 1);
                }
            }

            rt.localScale = new Vector3(baseScale.x * mul, baseScale.y * mul, baseScale.z);
            legacy.text = fitted;
        }

        private static float MeasureWidth(Text text, string value)
        {
            if (string.IsNullOrEmpty(value)) return 0f;

            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(100000f, 100000f));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;

            TextGenerator generator = new TextGenerator();
            generator.Populate(value, settings);
            return generator.lineCount > 0 ? generator.GetPreferredWidth(value, settings) : 0f;
        }

        private static void SetText(Transform node, string value)
        {
            if (node == null || value == null) return;

            Text legacy = node.GetComponent<Text>() ?? node.GetComponentInChildren<Text>(true);
            if (legacy != null)
            {
                if (!string.Equals(legacy.text, value, StringComparison.Ordinal))
                    legacy.text = value;
                return;
            }

            TextMeshProUGUI tmp = node.GetComponent<TextMeshProUGUI>()
                ?? node.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null && !string.Equals(tmp.text, value, StringComparison.Ordinal))
                tmp.text = value;
        }
    }
}
