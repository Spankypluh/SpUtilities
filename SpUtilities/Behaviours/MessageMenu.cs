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

        public static bool Blocked => (Instance != null && Instance._showing) || VersionWarning.Showing;

        private Text _type;
        private TextMeshProUGUI _typeTmp;
        private Text _message;
        private TextMeshProUGUI _messageTmp;
        private RectTransform _slideRect;
        private Vector3 _slideBaseScale;
        private Vector3 _slideBasePosition;
        private Vector3 _slideWidthAxis;
        private AudioSource _audio;
        private bool _showing;
        private float _remaining;
        private float _duration;
        private Color _messageColor = Color.white;

        private static readonly Color QuestColor = new Color(0.3f, 1f, 0.4f);
        private static readonly Color PhotonColor = new Color(1f, 0.6f, 0.1f);
        private static readonly Color MothershipColor = new Color(0.9f, 0.2f, 0.2f);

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

            ApplyFill(0f);
            gameObject.SetActive(true);

            PlayChime();
            Buzz();
        }

        private void ApplyKind(NotificationKind kind)
        {
            Color color = kind switch
            {
                NotificationKind.Quest => QuestColor,
                NotificationKind.Photon => PhotonColor,
                NotificationKind.Mothership => MothershipColor,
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
            ApplyFill(Mathf.Clamp01(1f - _remaining / _duration));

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

            _slideBaseScale = _slideRect.localScale;
            _slideBasePosition = _slideRect.localPosition;

            Vector3 axis = _slideRect.TransformVector(Vector3.right);
            Transform parent = _slideRect.parent;
            _slideWidthAxis = parent != null ? parent.InverseTransformVector(axis) : axis;
        }

        private void ApplyFill(float ratio)
        {
            if (_slideRect == null) return;

            Vector3 scale = _slideBaseScale;
            scale.x = _slideBaseScale.x * ratio;
            _slideRect.localScale = scale;

            Vector3 position = _slideBasePosition;
            position += _slideWidthAxis * (0.5f * _slideRect.sizeDelta.x * (ratio - 1f));
            _slideRect.localPosition = position;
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
