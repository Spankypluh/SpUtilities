using SpUtilities.Models;
using SpUtilities.Tools;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace SpUtilities.Behaviours
{
    internal class MessageMenu : MonoBehaviour
    {
        private const float DefaultDuration = 3.5f;
        private const float MinDuration = 0.5f;
        private const float HapticAmplitude = 0.6f;
        private const float HapticLength = 0.2f;
        private const int ChimeRate = 44100;
        private const float ChimeLength = 0.3f;
        private const float FirstToneLength = 0.12f;
        private const float FirstToneFrequency = 880f;
        private const float SecondToneFrequency = 1318.51f;

        public static MessageMenu Instance { get; private set; }

        public static bool Blocked => Instance != null && Instance._showing;

        private Text _type;
        private TextMeshProUGUI _typeTmp;
        private Text _message;
        private TextMeshProUGUI _messageTmp;
        private RectTransform _slideRect;
        private RectTransform _slideParent;
        private Image _slideImage;
        private float _slideLeft;
        private float _slideRight;
        private AudioSource _audio;
        private bool _showing;
        private float _remaining;
        private float _duration;
        private Color _messageColor = Color.white;

        private static readonly Color ErrorColor = new(1f, 0.55f, 0f);
        private static readonly Color WarnColor = new(0.95f, 0.18f, 0.18f);
        private static readonly Color QuestColor = new(0.3f, 1f, 0.4f);

        public static MessageMenu Bind(GameObject uiObject)
        {
            Transform found = Find(uiObject != null ? uiObject.transform : null);
            if (found == null)
            {
                Logging.Warning("no 'MessageMenu' under the UI, toasts off");
                return null;
            }

            MessageMenu menu = found.GetComponent<MessageMenu>() ?? found.gameObject.AddComponent<MessageMenu>();
            menu.Initialize();
            return menu;
        }

        public static void Hide(Transform uiRoot)
        {
            Transform found = Find(uiRoot);
            if (found != null)
                found.gameObject.SetActive(false);
        }

        public void Initialize()
        {
            Instance = this;

            BindText("Type", out _type, out _typeTmp);
            BindText("Message", out _message, out _messageTmp);
            BindSlide();

            if (_message != null)
                _messageColor = _message.color;
            else if (_messageTmp != null)
                _messageColor = _messageTmp.color;

            EnsureAudio();

            if (_type == null && _typeTmp == null)
                Logging.Warning("'MessageMenu' has no Type text");

            if (_message == null && _messageTmp == null)
                Logging.Warning("'MessageMenu' has no Message text");

            if (_slideRect == null)
                Logging.Warning("'MessageMenu' has no Slide bar");

            gameObject.SetActive(false);
        }

        public void Show(string type, string message, float duration = DefaultDuration)
        {
            Show(type, message, NotificationKind.Default, duration);
        }

        public void Show(string type, string message, NotificationKind kind, float duration = DefaultDuration)
        {
            SetPair(_type, _typeTmp, type ?? string.Empty);
            SetPair(_message, _messageTmp, message ?? string.Empty);
            ApplyKind(kind);

            _duration = Mathf.Max(MinDuration, duration);
            _remaining = _duration;
            _showing = true;

            ApplyFill(1f);
            gameObject.SetActive(true);

            PlayChime();
            Buzz();
        }

        private void ApplyKind(NotificationKind kind)
        {
            Color color = kind switch
            {
                NotificationKind.Error => ErrorColor,
                NotificationKind.Warn => WarnColor,
                NotificationKind.Quest => QuestColor,
                _ => _messageColor,
            };

            if (_message != null)
                _message.color = color;
            else if (_messageTmp != null)
                _messageTmp.color = color;
        }

        public void Update()
        {
            if (!_showing) return;

            _remaining -= Time.unscaledDeltaTime;
            ApplyFill(Mathf.Clamp01(_remaining / _duration));

            if (_remaining > 0f) return;

            _showing = false;
            gameObject.SetActive(false);
        }

        public void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private static Transform Find(Transform uiRoot)
        {
            if (uiRoot == null) return null;
            if (string.Equals(uiRoot.name, "MessageMenu", StringComparison.Ordinal)) return uiRoot;

            return NameUtils.FindChildRecursive(uiRoot, "MessageMenu");
        }

        private void BindSlide()
        {
            Transform found = NameUtils.FindChildRecursive(transform, "Slide");
            _slideRect = found as RectTransform;
            if (_slideRect == null) return;

            _slideParent = _slideRect.parent as RectTransform;
            _slideImage = _slideRect.GetComponent<Image>();

            if (_slideParent == null) return;

            _slideLeft = _slideRect.rect.xMin - _slideParent.rect.xMin;
            _slideRight = _slideRect.rect.xMax - _slideParent.rect.xMax;
        }

        private void ApplyFill(float ratio)
        {
            if (_slideRect == null) return;

            if (_slideImage != null && _slideImage.type == Image.Type.Filled)
            {
                _slideImage.fillAmount = ratio;
                return;
            }

            if (_slideParent == null) return;

            _slideRect.anchorMin = new Vector2(0f, _slideRect.anchorMin.y);
            _slideRect.anchorMax = new Vector2(ratio, _slideRect.anchorMax.y);
            _slideRect.offsetMin = new Vector2(_slideLeft, _slideRect.offsetMin.y);
            _slideRect.offsetMax = new Vector2(_slideRight, _slideRect.offsetMax.y);
        }

        private void BindText(string childName, out Text text, out TextMeshProUGUI tmp)
        {
            Transform found = NameUtils.FindChildRecursive(transform, childName);
            text = null;
            tmp = null;

            if (found == null) return;

            text = found.GetComponent<Text>() ?? found.GetComponentInChildren<Text>(true);
            if (text == null)
                tmp = found.GetComponent<TextMeshProUGUI>() ?? found.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        private static void SetPair(Text text, TextMeshProUGUI tmp, string value)
        {
            if (text != null)
            {
                if (!string.Equals(text.text, value, StringComparison.Ordinal))
                    text.text = value;
                return;
            }

            if (tmp != null && !string.Equals(tmp.text, value, StringComparison.Ordinal))
                tmp.text = value;
        }

        private void EnsureAudio()
        {
            _audio = GetComponent<AudioSource>() ?? GetComponentInChildren<AudioSource>(true);

            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            if (_audio.clip == null)
                _audio.clip = BuildChime();
        }

        private void PlayChime()
        {
            if (_audio == null || _audio.clip == null) return;

            _audio.Play();
        }

        private static void Buzz()
        {
            SendPulse(XRNode.LeftHand);
            SendPulse(XRNode.RightHand);
        }

        private static void SendPulse(XRNode hand)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
            if (device.isValid)
                device.SendHapticImpulse(0u, HapticAmplitude, HapticLength);
        }

        private static AudioClip BuildChime()
        {
            int samples = Mathf.CeilToInt(ChimeRate * ChimeLength);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)ChimeRate;
                bool first = t < FirstToneLength;
                float segment = first ? t : t - FirstToneLength;
                float frequency = first ? FirstToneFrequency : SecondToneFrequency;
                float envelope = Mathf.Min(segment * 60f, 1f) * Mathf.Exp(-segment * 16f);

                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.45f;
            }

            AudioClip clip = AudioClip.Create("SpNotificationChime", samples, 1, ChimeRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
