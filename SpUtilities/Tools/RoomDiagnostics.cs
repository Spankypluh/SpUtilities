using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using System;
using System.Collections.Generic;

namespace SpUtilities.Tools
{
    internal sealed class RoomDiagnostics : IConnectionCallbacks, IInRoomCallbacks, IMatchmakingCallbacks
    {
        public static readonly RoomDiagnostics Instance = new RoomDiagnostics();

        private ClientState _state;
        private bool _stateKnown;
        private bool _hasJoinStart;
        private bool _seenFirstJoin;
        private DateTime _joinStartedAt;

        private static string Trim(string text)
        {
            if (string.IsNullOrEmpty(text)) return "none";
            return text.Length > 160 ? text.Substring(0, 160) : text;
        }

        public string JoinAgeText
        {
            get
            {
                if (!_hasJoinStart) return "sinceJoin=n/a";
                return "sinceJoin=" + (int)(DateTime.UtcNow - _joinStartedAt).TotalMilliseconds + "ms";
            }
        }

        public void Tick()
        {
            ClientState state = PhotonNetwork.NetworkClientState;
            if (_stateKnown && state == _state) return;

            if (_stateKnown)
            {
                Logging.Info($"[NET] state {_state} -> {state} inRoom={PhotonNetwork.InRoom}");

                if (state == ClientState.Joining)
                {
                    _joinStartedAt = DateTime.UtcNow;
                    _hasJoinStart = true;
                }
            }

            _state = state;
            _stateKnown = true;
        }

        public void OnDisconnected(DisconnectCause cause)
        {
            string room = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "none";
            Logging.Info($"[NET] disconnected cause={cause} room={room} {JoinAgeText}");
        }

        public void OnPlayerEnteredRoom(Player newPlayer)
        {
        }

        public void OnPlayerLeftRoom(Player otherPlayer)
        {
        }

        public void OnMasterClientSwitched(Player newMasterClient)
        {
        }

        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
        {
        }

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
        {
        }

        public void OnConnected()
        {
            Logging.Info("[NET] connected");
        }

        public void OnConnectedToMaster()
        {
            Logging.Info("[NET] connected to master");
        }

        public void OnRegionListReceived(RegionHandler regionHandler)
        {
        }

        public void OnCustomAuthenticationResponse(Dictionary<string, object> data)
        {
        }

        public void OnCustomAuthenticationFailed(string debugMessage)
        {
            Logging.Warning($"[NET] authentication failed: {debugMessage}");
        }

        public void OnJoinedRoom()
        {
            Logging.Info("[NET] joined room");

            if (!_seenFirstJoin)
            {
                _seenFirstJoin = true;
                return;
            }

            MessageMenu.Instance?.Show("Joined room", PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "unknown");
        }

        public void OnCreatedRoom()
        {
            Logging.Info("[NET] created room");
        }

        public void OnPreLeavingRoom()
        {
            Logging.Info("[NET] pre-leaving room");
        }

        public void OnLeftRoom()
        {
            Logging.Info("[NET] left room");
        }

        public void OnJoinRoomFailed(short returnCode, string message)
        {
            Logging.Warning($"[NET] join failed rc={returnCode} msg={Trim(message)}");
            if (IsRoomMissing(message)) return;
            MessageMenu.Instance?.Show("Room error", Trim(message), NotificationKind.Error);
        }

        private static bool IsRoomMissing(string message) =>
            message != null && message.IndexOf("does not exist", StringComparison.OrdinalIgnoreCase) >= 0;

        public void OnCreateRoomFailed(short returnCode, string message)
        {
            Logging.Warning($"[NET] create failed rc={returnCode} msg={Trim(message)}");
            MessageMenu.Instance?.Show("Room error", Trim(message), NotificationKind.Error);
        }

        public void OnJoinRandomFailed(short returnCode, string message)
        {
            Logging.Warning($"[NET] joinrandom failed rc={returnCode} msg={Trim(message)}");
            MessageMenu.Instance?.Show("Room error", Trim(message), NotificationKind.Error);
        }

        public void OnFriendListUpdate(List<FriendInfo> friendList)
        {
        }
    }
}
