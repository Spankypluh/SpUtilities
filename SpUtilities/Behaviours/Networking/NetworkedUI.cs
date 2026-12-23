using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Pages;
using SpUtilities.Tools;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpUtilities.Behaviours.Networking
{
    internal sealed class NetworkedUI : MonoBehaviourPunCallbacks
    {
        public const string KeyOpen = "Open";
        public const string KeyPage = "Page";
        public const string KeySelection = "Selection";
        public const string KeyModOn = "ModOn";

        private const string PropertyKey = "SpUtilities";
        private const int PropertyVersion = 1;
        private const byte EventCode = 176;
        private const int EventId = 0x53705549;
        private const float RaiseInterval = 0.25f;
        private const float ReconcileInterval = 0.5f;
        private const string Separator = "\u001F";

        private readonly Dictionary<int, NetworkPlayer> _players = [];
        private readonly List<int> _staleIds = [];

        private ExpandController _expand;
        private BaseHandler _pages;
        private MainPage _mainPage;
        private Hashtable _state;
        private string _lastState;
        private bool _isStateReady;
        private float _propertySetTimer;
        private float _reconcileTimer;

        public void Awake()
        {
            PhotonNetwork.NetworkingClient.EventReceived += OnEvent;
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PropertyKey, PropertyVersion } });
        }

        public void Initialize(ExpandController expand, BaseHandler pages, MainPage mainPage)
        {
            _expand = expand;
            _pages = pages;
            _mainPage = mainPage;
        }

        public void OnUiStateChanged(bool isOpen) => PushState();

        public void Update()
        {
            _propertySetTimer = Mathf.Max(_propertySetTimer - Time.unscaledDeltaTime, 0f);

            if (PhotonNetwork.InRoom && _isStateReady && _propertySetTimer <= 0f)
            {
                _isStateReady = false;
                _propertySetTimer = RaiseInterval;
                SendState(CompatiblePlayers());
            }

            if (!PhotonNetwork.InRoom)
            {
                if (_players.Count > 0 || _lastState != null)
                    ResetSession();

                return;
            }

            _reconcileTimer += Time.deltaTime;
            if (_reconcileTimer < ReconcileInterval) return;

            _reconcileTimer = 0f;
            PushState();
            Reconcile();
        }

        public sealed override void OnJoinedRoom()
        {
            base.OnJoinedRoom();

            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { PropertyKey, PropertyVersion } });

            foreach (Player player in PhotonNetwork.PlayerListOthers)
            {
                if (IsPeer(player))
                    EnsurePlayer(player);
            }

            PushState();
            _isStateReady = true;
        }

        public sealed override void OnLeftRoom()
        {
            base.OnLeftRoom();
            ResetSession();
        }

        public sealed override void OnPlayerEnteredRoom(Player newPlayer)
        {
            base.OnPlayerEnteredRoom(newPlayer);

            if (!IsPeer(newPlayer)) return;

            EnsurePlayer(newPlayer);
            SendState(new[] { newPlayer });
        }

        public sealed override void OnPlayerLeftRoom(Player otherPlayer)
        {
            base.OnPlayerLeftRoom(otherPlayer);

            if (otherPlayer != null)
                RemovePlayer(otherPlayer.ActorNumber);
        }

        public sealed override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
        {
            base.OnPlayerPropertiesUpdate(targetPlayer, changedProps);

            if (targetPlayer == null || targetPlayer.IsLocal) return;
            if (changedProps == null || !changedProps.ContainsKey(PropertyKey)) return;

            if (IsPeer(targetPlayer))
            {
                EnsurePlayer(targetPlayer);
                SendState(new[] { targetPlayer });
            }
            else
            {
                RemovePlayer(targetPlayer.ActorNumber);
            }
        }

        private void PushState()
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null) return;

            int open = _expand != null && _expand.IsOpen ? 1 : 0;
            int page = _pages != null ? _pages.CurrentPage : 0;
            int selection = _mainPage != null ? _mainPage.SelectedModIndex : 0;
            int modOn = _mainPage != null && _mainPage.SelectedModEnabled ? 1 : 0;

            string key = string.Join(Separator,
                open.ToString(CultureInfo.InvariantCulture),
                page.ToString(CultureInfo.InvariantCulture),
                selection.ToString(CultureInfo.InvariantCulture),
                modOn.ToString(CultureInfo.InvariantCulture));

            if (string.Equals(key, _lastState)) return;

            _lastState = key;
            _state = new Hashtable
            {
                { KeyOpen, open },
                { KeyPage, page },
                { KeySelection, selection },
                { KeyModOn, modOn }
            };
            _isStateReady = true;
        }

        private void OnEvent(EventData eventData)
        {
            if (eventData.Code != EventCode) return;
            if (eventData.CustomData is not object[] content || content.Length < 2) return;
            if (content[0] is not int id || id != EventId) return;
            if (content[1] is not Hashtable properties) return;

            Player sender = PhotonNetwork.CurrentRoom?.GetPlayer(eventData.Sender);
            if (sender == null || sender.IsLocal) return;

            EnsurePlayer(sender);
            if (_players.TryGetValue(sender.ActorNumber, out NetworkPlayer component) && component != null)
                component.ApplyState(properties);
        }

        private void SendState(Player[] targets)
        {
            if (!PhotonNetwork.InRoom || _state == null || targets == null || targets.Length == 0) return;

            int[] actors = new int[targets.Length];
            for (int i = 0; i < targets.Length; i++)
                actors[i] = targets[i].ActorNumber;

            RaiseEventOptions options = new() { TargetActors = actors };
            PhotonNetwork.RaiseEvent(EventCode, new object[] { EventId, _state }, options, SendOptions.SendReliable);
        }

        private static Player[] CompatiblePlayers()
        {
            Player[] others = PhotonNetwork.PlayerListOthers;
            List<Player> targets = new();

            foreach (Player player in others)
            {
                if (IsPeer(player))
                    targets.Add(player);
            }

            return targets.ToArray();
        }

        private static bool IsPeer(Player player)
        {
            if (player == null || player.CustomProperties == null) return false;
            if (!player.CustomProperties.TryGetValue(PropertyKey, out object value)) return false;

            return value is int version && version == PropertyVersion;
        }

        private void EnsurePlayer(Player player)
        {
            if (player == null || _players.ContainsKey(player.ActorNumber)) return;

            GameObject holder = new GameObject($"SpNet_{player.ActorNumber}");
            holder.transform.SetParent(transform, false);

            NetworkPlayer component = holder.AddComponent<NetworkPlayer>();
            component.Initialize(player);
            _players[player.ActorNumber] = component;
        }

        private void RemovePlayer(int actorNumber)
        {
            if (!_players.TryGetValue(actorNumber, out NetworkPlayer component)) return;

            if (component != null) Destroy(component.gameObject);
            _players.Remove(actorNumber);
        }

        private void RemoveAllPlayers()
        {
            foreach (NetworkPlayer component in _players.Values)
            {
                if (component != null) Destroy(component.gameObject);
            }

            _players.Clear();
        }

        private void Reconcile()
        {
            _staleIds.Clear();
            foreach (KeyValuePair<int, NetworkPlayer> entry in _players)
            {
                if (entry.Value == null)
                    _staleIds.Add(entry.Key);
            }

            foreach (int id in _staleIds)
                _players.Remove(id);
            _staleIds.Clear();

            foreach (NetworkPlayer component in _players.Values)
                component.Reconcile(ModConfig.MirrorRemoteUi);
        }

        private void ResetSession()
        {
            RemoveAllPlayers();
            _state = null;
            _lastState = null;
            _isStateReady = false;
            _propertySetTimer = 0f;
            _reconcileTimer = 0f;
        }
    }
}
