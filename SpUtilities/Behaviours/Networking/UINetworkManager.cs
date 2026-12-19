using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Models;
using SpUtilities.Pages;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpUtilities.Behaviours.Networking
{
    internal class UINetworkManager : MonoBehaviour, IInRoomCallbacks
    {
        private const float ReconcileInterval = 0.5f;
        private const string Separator = "\u001F";
        private const int StateFieldCount = 9;

        private readonly Dictionary<int, RemoteUI> _remoteUIs = [];
        private readonly List<int> _staleIds = [];

        private ExpandController _expand;
        private BaseHandler _pages;
        private MainPage _mainPage;
        private bool _modPropSet;
        private float _reconcileTimer;
        private string _lastState;

        public void Awake() => PhotonNetwork.AddCallbackTarget(this);

        public void Initialize(ExpandController expand, BaseHandler pages, MainPage mainPage)
        {
            _expand = expand;
            _pages = pages;
            _mainPage = mainPage;
        }

        public void OnDestroy()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
            RemoveAllRemoteUIs();
        }

        public void OnUiStateChanged(bool isOpen) => PushState();

        public void Update()
        {
            if (!PhotonNetwork.InRoom)
            {
                if (_modPropSet || _remoteUIs.Count > 0)
                    ResetSession();

                return;
            }

            if (PhotonNetwork.LocalPlayer == null) return;

            if (!_modPropSet)
            {
                _modPropSet = true;
                PushState();
            }

            if (!ModConfig.MirrorRemoteUi)
                RemoveAllRemoteUIs();

            _reconcileTimer += Time.deltaTime;
            if (_reconcileTimer < ReconcileInterval) return;

            _reconcileTimer = 0f;
            Reconcile();
            PushState();
        }

        private void PushState()
        {
            if (!PhotonNetwork.InRoom) return;
            if (PhotonNetwork.LocalPlayer == null) return;

            string state = SerializeState();
            if (string.Equals(state, _lastState, StringComparison.Ordinal)) return;

            _lastState = state;
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { Constants.PropState, state } });
        }

        private string SerializeState()
        {
            int open = _expand != null && _expand.IsOpen ? 1 : 0;
            int page = _pages != null ? _pages.CurrentPage : 0;
            int sel = _mainPage != null ? _mainPage.SelectedModIndex : 0;
            int modOn = _mainPage != null && _mainPage.SelectedModEnabled ? 1 : 0;

            return BuildState(open, page, sel, modOn, MediaBridge.Instance?.GetFocusedSession());
        }

        private static string BuildState(int open, int page, int sel, int modOn, MediaBridge.Session media)
        {
            return string.Join(Separator,
                open.ToString(CultureInfo.InvariantCulture),
                page.ToString(CultureInfo.InvariantCulture),
                sel.ToString(CultureInfo.InvariantCulture),
                modOn.ToString(CultureInfo.InvariantCulture),
                media?.Title ?? string.Empty,
                media?.Artist ?? string.Empty,
                media?.PlaybackStatus ?? string.Empty,
                media != null ? media.Position.ToString(CultureInfo.InvariantCulture) : "0",
                media != null ? media.EndTime.ToString(CultureInfo.InvariantCulture) : "0");
        }

        private static void ApplyRemoteState(Player player, RemoteUI ui)
        {
            if (player == null || ui == null) return;
            if (player.CustomProperties == null) return;
            if (!player.CustomProperties.TryGetValue(Constants.PropState, out object value) || value is not string raw)
                return;

            ApplyStateString(raw, ui);
        }

        private static void ApplyStateString(string raw, RemoteUI ui)
        {
            if (ui == null || raw == null) return;

            string[] parts = raw.Split(new[] { Separator }, StringSplitOptions.None);
            if (parts.Length < StateFieldCount) return;

            ui.SetOpen(parts[0] == "1");

            if (int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int page))
                ui.ApplyPage(page);

            if (int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sel))
                ui.ApplySelection(sel);

            ui.ApplyModOn(parts[3] == "1");
            ui.ApplyMedia(ParseMedia(parts));
        }

        private static MediaBridge.Session ParseMedia(string[] parts)
        {
            string title = parts[4];
            string artist = parts[5];
            string status = parts[6];
            double position = ParseDouble(parts[7]);
            double end = ParseDouble(parts[8]);

            if (title.Length == 0 && artist.Length == 0 && status.Length == 0 && position <= 0.0 && end <= 0.0)
                return null;

            return new MediaBridge.Session
            {
                Title = title,
                Artist = artist,
                PlaybackStatus = status,
                Position = position,
                EndTime = end
            };
        }

        private static double ParseDouble(string value) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number
                : 0.0;

        private void Reconcile()
        {
            _staleIds.Clear();
            foreach (KeyValuePair<int, RemoteUI> entry in _remoteUIs)
            {
                if (entry.Value == null)
                    _staleIds.Add(entry.Key);
            }

            foreach (int id in _staleIds)
                _remoteUIs.Remove(id);
            _staleIds.Clear();

            foreach (Player player in PhotonNetwork.PlayerListOthers)
            {
                if (_remoteUIs.TryGetValue(player.ActorNumber, out RemoteUI existing) && existing != null)
                    ApplyRemoteState(player, existing);
                else
                    TryCreateRemoteUI(player);
            }
        }

        private void TryCreateRemoteUI(Player player)
        {
            if (player == null || !ModConfig.MirrorRemoteUi) return;
            if (!HasMod(PhotonNetwork.LocalPlayer)) return;
            if (_remoteUIs.ContainsKey(player.ActorNumber) || !HasMod(player)) return;
            if (!RigLocator.TryGetLeftForearm(player, out Transform forearm)) return;

            RemoteUI ui = RemoteUI.Create(forearm, player, IsOpen(player));
            if (ui == null) return;

            _remoteUIs[player.ActorNumber] = ui;
            ApplyRemoteState(player, ui);
        }

        private void RemoveRemoteUI(int actorNumber)
        {
            if (!_remoteUIs.TryGetValue(actorNumber, out RemoteUI ui)) return;

            if (ui != null) Destroy(ui.gameObject);
            _remoteUIs.Remove(actorNumber);
        }

        private void RemoveAllRemoteUIs()
        {
            if (_remoteUIs.Count == 0) return;

            foreach (RemoteUI ui in _remoteUIs.Values)
            {
                if (ui != null) Destroy(ui.gameObject);
            }

            _remoteUIs.Clear();
        }

        private void ResetSession()
        {
            RemoveAllRemoteUIs();
            _modPropSet = false;
            _lastState = null;
            _reconcileTimer = 0f;
        }

        private static bool HasMod(Player player)
            => player != null
                && player.CustomProperties != null
                && player.CustomProperties.TryGetValue(Constants.PropState, out object value)
                && value is string;

        private static bool IsOpen(Player player)
        {
            if (player == null || player.CustomProperties == null) return false;
            if (!player.CustomProperties.TryGetValue(Constants.PropState, out object value) || value is not string raw)
                return false;

            string[] parts = raw.Split(new[] { Separator }, StringSplitOptions.None);
            return parts.Length > 0 && parts[0] == "1";
        }

        public void OnPlayerEnteredRoom(Player newPlayer)
        {
            TryCreateRemoteUI(newPlayer);
        }

        public void OnPlayerLeftRoom(Player otherPlayer)
        {
            RemoveRemoteUI(otherPlayer.ActorNumber);
        }

        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
        {
            if (targetPlayer == null || targetPlayer.IsLocal) return;
            if (!changedProps.ContainsKey(Constants.PropState)) return;

            if (_remoteUIs.TryGetValue(targetPlayer.ActorNumber, out RemoteUI ui) && ui != null)
                ApplyRemoteState(targetPlayer, ui);
            else
                TryCreateRemoteUI(targetPlayer);
        }

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) { }

        public void OnMasterClientSwitched(Player newMasterClient) { }
    }
}
