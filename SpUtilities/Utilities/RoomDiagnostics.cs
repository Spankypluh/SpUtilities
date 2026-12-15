using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

namespace SpUtilities;

internal sealed class RoomDiagnostics : IConnectionCallbacks, IInRoomCallbacks
{
    public static readonly RoomDiagnostics Instance = new RoomDiagnostics();

    private ClientState _state;
    private bool _stateKnown;
    private bool _hasJoinStart;
    private DateTime _joinStartedAt;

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
}
