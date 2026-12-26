using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Pages
{
    internal class RoomInfo : MonoBehaviour, IUIPage
    {
        private const float RefreshInterval = 1f;

        private readonly PageBuilder _builder = PageBuilder.Create();

        private ExpandController _expand;
        private PageView _view;
        private bool _ready;
        private bool _dirty = true;
        private float _refreshTimer;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;
            _view = new PageView(transform);

            _ready = _view.IsReady;
            if (!_ready)
                Logging.Warning($"'{name}' page has no Grid or Line template");
        }

        public void OnEnable() => _dirty = true;

        public void Update()
        {
            if (!_ready) return;

            if (_expand == null || (!_expand.IsMirror && !_expand.IsOpen))
            {
                _dirty = true;
                return;
            }

            _refreshTimer += Time.deltaTime;
            if (!_dirty && _refreshTimer < RefreshInterval) return;

            _refreshTimer = 0f;
            _dirty = false;
            Refresh();
        }

        public void Move(int delta) { }

        public void Activate() { }

        private void Refresh()
        {
            Room room = PhotonNetwork.CurrentRoom;

            _builder.Clear();

            if (room == null)
            {
                _builder.AddText("Not currently connected to a room");
                _view.SetLines(_builder.Lines);
                return;
            }

            int ping = PhotonNetwork.NetworkingClient is LoadBalancingClient client &&
                client.LoadBalancingPeer is LoadBalancingPeer peer ? peer.RoundTripTime : -1;

            string host = PhotonNetwork.MasterClient != null ? PhotonNetwork.MasterClient.NickName : "none";
            string you = PhotonNetwork.IsMasterClient ? "Host" : "Player";

            _builder.AddLine(() => "Room ID", () => room.Name);
            _builder.AddLine(() => "Privacy", () => room.IsVisible ? "Public" : "Private");
            _builder.AddLine(() => "Joinable", () => room.IsOpen ? "Open" : "Closed");
            _builder.AddLine(() => "Capacity", () => room.MaxPlayers.ToString());
            _builder.AddLine(() => "Host", () => host);
            _builder.AddLine(() => "You", () => you);
            _builder.AddLine(() => "Ping", () => ping >= 0 ? ping + " ms" : "n/a");
            _builder.AddLine(() => "Region", () => RoomUtility.GetRegion());
            _builder.AddLine(() => "Game Mode", () => RoomUtility.GetGamemode(room));
            _builder.AddLine(() => "Queue", () => RoomUtility.GetQueue(room));
            _builder.AddLine(() => "Participation", () => room.PlayerCount + " out of " + room.MaxPlayers);

            _view.SetLines(_builder.Lines);
        }
    }
}
