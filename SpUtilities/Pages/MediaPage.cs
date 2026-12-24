using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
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
        private const int AccentSampleBudget = 4096;
        private const float AccentMinValue = 0.55f;
        private const float MinHueGap = 0.08f;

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
        private Transform _albumCover;
        private RawImage _coverRaw;
        private Image _coverImage;
        private Texture2D _coverTexture;
        private string _lastThumbnail;
        private RingColorController _rings;
        private Color? _accentTop;
        private Color? _accentBottom;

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
            _rings = uiObject != null ? uiObject.GetComponent<RingColorController>() : null;
            if (_rings == null && expand != null)
                _rings = expand.GetComponent<RingColorController>();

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

            _albumCover = Find("AlbumCover");
            if (_albumCover != null)
            {
                _coverRaw = _albumCover.GetComponent<RawImage>();
                _coverImage = _albumCover.GetComponent<Image>();
            }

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

            if (_accentTop.HasValue && _accentBottom.HasValue)
                _rings?.SetAccent(_accentTop.Value, _accentBottom.Value);
        }

        public void OnDisable() => _rings?.ClearAccent();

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
                    SetText(_length, "-" + FormatTime(lengthSecond));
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

            UpdateAlbumCover(session);
        }

        private void UpdateAlbumCover(MediaBridge.Session session)
        {
            if (_coverRaw == null && _coverImage == null) return;

            string thumbnail = session?.Thumbnail;
            if (string.Equals(thumbnail, _lastThumbnail, StringComparison.Ordinal)) return;
            _lastThumbnail = thumbnail;

            if (string.IsNullOrEmpty(thumbnail))
            {
                ClearAlbumCover();
                return;
            }

            byte[] data;
            try
            {
                data = Convert.FromBase64String(thumbnail);
            }
            catch (FormatException)
            {
                return;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(data))
            {
                Destroy(texture);
                return;
            }

            texture.filterMode = FilterMode.Bilinear;

            if (_coverTexture != null)
                Destroy(_coverTexture);
            _coverTexture = texture;

            if (_coverRaw != null)
                _coverRaw.texture = texture;

            if (_coverImage != null)
            {
                _coverImage.sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
                _coverImage.preserveAspect = true;
            }

            VibrantPair pair = FindMostVibrant(texture);
            _accentTop = pair.Top;
            _accentBottom = pair.Bottom;
            if (isActiveAndEnabled && _accentTop.HasValue && _accentBottom.HasValue)
                _rings?.SetAccent(_accentTop.Value, _accentBottom.Value);
        }

        private readonly struct VibrantPair
        {
            public readonly Color? Top;
            public readonly Color? Bottom;

            public VibrantPair(Color? top, Color? bottom)
            {
                Top = top;
                Bottom = bottom;
            }
        }

        private static VibrantPair FindMostVibrant(Texture2D texture)
        {
            Color32[] pixels;
            try
            {
                pixels = texture.GetPixels32();
            }
            catch (UnityException)
            {
                return new VibrantPair(Color.magenta, Color.magenta);
            }

            if (pixels.Length == 0) return new VibrantPair(Color.magenta, Color.magenta);

            int stride = Mathf.Max(1, pixels.Length / AccentSampleBudget);

            Dictionary<int, int> counts = [];
            Dictionary<int, Vector3> sums = [];

            for (int i = 0; i < pixels.Length; i += stride)
            {
                Color32 p = pixels[i];
                int key = (p.r >> 4 << 8) | (p.g >> 4 << 4) | (p.b >> 4);

                counts[key] = counts.TryGetValue(key, out int c) ? c + 1 : 1;
                sums.TryGetValue(key, out Vector3 sum);
                sums[key] = sum + new Vector3(p.r, p.g, p.b);
            }

            float bestScore = -1f;
            float bestHue = 0f;
            Color best = Color.magenta;

            float secondScore = -1f;
            Color second = Color.magenta;

            foreach (KeyValuePair<int, int> entry in counts)
            {
                Vector3 sum = sums[entry.Key];
                Color color = new Color(sum.x / entry.Value / 255f,
                    sum.y / entry.Value / 255f, sum.z / entry.Value / 255f);

                Color.RGBToHSV(color, out float hue, out float saturation, out float value);
                if (value < 0.2f) continue;

                float score = entry.Value * (0.25f + saturation);

                if (score > bestScore)
                {
                    secondScore = bestScore;
                    second = best;

                    bestScore = score;
                    best = Color.HSVToRGB(hue, saturation, Mathf.Max(value, AccentMinValue));
                    bestHue = hue;
                    continue;
                }

                float hueGap = Mathf.Abs(hue - bestHue);
                hueGap = Mathf.Min(hueGap, 1f - hueGap);
                if (hueGap < MinHueGap) continue;

                if (score <= secondScore) continue;

                secondScore = score;
                second = Color.HSVToRGB(hue, saturation, Mathf.Max(value, AccentMinValue));
            }

            if (bestScore < 0f) return new VibrantPair(Color.magenta, Color.magenta);

            if (secondScore < 0f)
                second = GetComplement(best);

            return new VibrantPair(best, second);
        }

        private static Color GetComplement(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            hue = (hue - 1f / 6f + 1f) % 1f;
            return Color.HSVToRGB(hue, saturation, value);
        }

        private void ClearAlbumCover()
        {
            if (_coverTexture != null)
            {
                Destroy(_coverTexture);
                _coverTexture = null;
            }

            if (_coverRaw != null)
                _coverRaw.texture = null;

            if (_coverImage != null)
                _coverImage.sprite = null;

            _accentTop = null;
            _accentBottom = null;
            _rings?.ClearAccent();
        }

        private static string FormatTime(int totalSeconds) =>
            $"{totalSeconds / 60}:{totalSeconds % 60:00}";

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
