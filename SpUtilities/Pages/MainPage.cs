using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Behaviours;
using SpUtilities.Behaviours.Networking;
using SpUtilities.Models;
using SpUtilities.Models.Mods;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Pages
{
    internal class MainPage : MonoBehaviour, IUIPage
    {
        private const float RefreshInterval = 1f;
        private const float ModRefreshInterval = 0.5f;
        private const float StatsInterval = 0.5f;

        private ExpandController _expand;
        private Text _name;
        private Text _time;
        private Text _day;
        private Text _modName;
        private Text _modStatus;
        private string _modNameCache;
        private string _modStatusCache;
        private int _modIndex;
        private float _timer;
        private float _modTimer;
        private Text _fps;
        private Text _ping;
        private int _statFrames;
        private float _statTimer;

        public int SelectedModIndex => _modIndex;

        public bool SelectedModEnabled =>
            _modIndex >= 0 && _modIndex < ModRegistry.All.Count && ModRegistry.All[_modIndex].Enabled;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;

            _name = FindField("Name");
            _time = FindField("Time");
            _day = FindField("Day");
            _modName = FindModField(PageParts.ModNameName);
            _modStatus = FindModField(PageParts.ToggleName);
            _fps = FindField("Fps");
            _ping = FindField("Ping");

            if (_expand != null && _expand.IsMirror)
            {
                if (_fps != null) _fps.gameObject.SetActive(false);
                if (_ping != null) _ping.gameObject.SetActive(false);
            }

            if (_name == null || _time == null || _day == null)
                Logging.Warning("Main page missing Name, Time or Day text");

            if (_modName == null || _modStatus == null)
                Logging.Warning("Main page missing ModName or Toggle text, mod list empty");

            Refresh();
            RefreshMods();
        }

        public void OnEnable()
        {
            Refresh();
            RefreshMods();
        }

        public void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= RefreshInterval)
            {
                _timer = 0f;
                Refresh();
            }

            _modTimer += Time.deltaTime;
            if (_modTimer >= ModRefreshInterval)
            {
                _modTimer = 0f;
                RefreshMods();
            }

            _statFrames++;
            _statTimer += Time.unscaledDeltaTime;
            if (_statTimer >= StatsInterval)
            {
                RefreshStats();
                _statFrames = 0;
                _statTimer = 0f;
            }
        }

        public void Move(int delta) => MoveMod(delta);

        public void Activate() => SelectMod();

        private void MoveMod(int delta)
        {
            int count = ModRegistry.All.Count;
            if (count == 0) return;

            _modIndex = ((_modIndex + delta) % count + count) % count;
            RefreshMods();
        }

        private void SelectMod()
        {
            int count = ModRegistry.All.Count;
            if (count == 0) return;

            if (_modIndex >= count) _modIndex = 0;

            ModRegistry.Toggle(ModRegistry.All[_modIndex]);
            RefreshMods();
        }

        private void RefreshMods()
        {
            int count = ModRegistry.All.Count;
            if (count == 0)
            {
                ApplyMod(_modName, "No mods", ref _modNameCache);
                ApplyMod(_modStatus, string.Empty, ref _modStatusCache);
                return;
            }

            if (_modIndex >= count) _modIndex = 0;

            if (_expand != null && _expand.IsMirror)
            {
                MirrorInfo info = _expand.Mirror;
                int mirrorIndex = info != null ? Mathf.Clamp(info.SelectedMod, 0, count - 1) : 0;
                ModDefinition mirrorMod = ModRegistry.All[mirrorIndex];

                ApplyMod(_modName, mirrorMod.Name, ref _modNameCache);
                ApplyMod(_modStatus, mirrorMod.HasToggle ? PageBuilder.StatusLabel(info != null && info.SelectedModOn) : string.Empty, ref _modStatusCache);
                return;
            }

            ModDefinition mod = ModRegistry.All[_modIndex];
            ApplyMod(_modName, mod.Name, ref _modNameCache);
            ApplyMod(_modStatus, mod.HasToggle ? PageBuilder.StatusLabel(mod.Enabled) : string.Empty, ref _modStatusCache);
        }

        private static void ApplyMod(Text target, string value, ref string cache)
        {
            if (target == null || string.Equals(cache, value, StringComparison.Ordinal)) return;

            cache = value;
            target.text = value;
        }

        private void Refresh()
        {
            DateTime now = DateTime.Now;

            SetText(_name, DisplayName());
            SetText(_time, now.ToString("h:mm tt"));
            SetText(_day, DayText(now));
        }

        private void RefreshStats()
        {
            if (_expand != null && _expand.IsMirror) return;

            if (_fps != null)
                SetText(_fps, $"FPS\n{Mathf.FloorToInt(_statFrames / _statTimer)}");

            if (_ping == null) return;

            int ping = PhotonNetwork.NetworkingClient is LoadBalancingClient client &&
                client.LoadBalancingPeer is LoadBalancingPeer peer ? peer.RoundTripTime : -1;

            bool show = ping != -1;
            if (_ping.gameObject.activeSelf != show)
                _ping.gameObject.SetActive(show);

            if (show)
                SetText(_ping, $"Ping\n{ping}");
        }

        private string DisplayName()
        {
            if (_expand != null && _expand.IsMirror)
            {
                string ownerName = _expand.Mirror?.Owner?.NickName;
                if (!string.IsNullOrEmpty(ownerName)) return ownerName;
            }

            return PlayerName();
        }

        private Text FindField(string fieldName) =>
            NameUtils.FindChildRecursive(transform, fieldName)?.GetComponent<Text>();

        private Text FindModField(string fieldName)
        {
            Transform found = NameUtils.FindChildRecursive(transform, fieldName);
            return found != null ? found.GetComponentInChildren<Text>(true) : null;
        }

        private static void SetText(Text field, string value)
        {
            if (field != null && !string.Equals(field.text, value, StringComparison.Ordinal))
                field.text = value;
        }

        private static string PlayerName()
        {
            string nickName = PhotonNetwork.LocalPlayer?.NickName;
            return string.IsNullOrEmpty(nickName) ? Environment.UserName : nickName;
        }

        private static string DayText(DateTime date)
        {
            int day = date.Day;
            string suffix;
            int tens = day % 100;

            if (tens == 11 || tens == 12 || tens == 13)
            {
                suffix = "th";
            }
            else
            {
                switch (day % 10)
                {
                    case 1:
                        suffix = "st";
                        break;
                    case 2:
                        suffix = "nd";
                        break;
                    case 3:
                        suffix = "rd";
                        break;
                    default:
                        suffix = "th";
                        break;
                }
            }

            return $"{date:dddd, MMMM} {day}{suffix}, {date:yyyy}";
        }
    }
}
