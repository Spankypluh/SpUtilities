using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SpUtilities.Pages
{
    internal class Scoreboard : MonoBehaviour, IInRoomCallbacks, IUIPage
    {
        private const int PlayersPerPage = 10;
        private const float RefreshInterval = 1f;

        private readonly Dictionary<int, Color> _playerColors = [];
        private readonly PageBuilder _builder = PageBuilder.Create();

        private ExpandController _expand;
        private PageView _view;
        private PageChrome _chrome;
        private bool _ready;
        private bool _dirty = true;
        private float _refreshTimer;
        private int _page;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;
            _view = new PageView(transform);
            _chrome = new PageChrome(transform);

            _ready = _view.IsReady;
            if (!_ready)
            {
                Logging.Warning($"'{name}' page has no Grid or Line template");
                return;
            }

            PhotonNetwork.AddCallbackTarget(this);
        }

        public void OnEnable() => _dirty = true;

        public void OnDestroy() => PhotonNetwork.RemoveCallbackTarget(this);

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

        public void Move(int delta) => ChangePage(delta);

        public void Activate() { }

        private void ChangePage(int direction)
        {
            int pageCount = PageCount();
            if (pageCount <= 1) return;

            _page = ((_page + direction) % pageCount + pageCount) % pageCount;
            Refresh();
        }

        private void Refresh()
        {
            Player[] players = PhotonNetwork.InRoom ? PhotonNetwork.PlayerList : new Player[0];

            int pageCount = Mathf.Max(1, Mathf.CeilToInt(players.Length / (float)PlayersPerPage));
            _page = Mathf.Clamp(_page, 0, pageCount - 1);

            _chrome.SetDescription(Describe(pageCount));
            RigLocator.CollectPlayerColors(_playerColors);

            _builder.Clear();

            int start = _page * PlayersPerPage;
            for (int i = 0; i < PlayersPerPage; i++)
            {
                int index = start + i;
                if (index >= players.Length) break;

                Player player = players[index];
                _builder.AddSwatchLine(
                    () => BuildLabel(player),
                    () => SwatchFor(player),
                    () => MaterialFor(player));
            }

            _view.SetLines(_builder.Lines);
        }

        private string Describe(int pageCount)
        {
            string info = RoomUtility.GetRoomInfo(PhotonNetwork.CurrentRoom);
            if (pageCount <= 1) return $"{info} ";

            return $"{info}  ·  page {_page + 1}/{pageCount}";
        }

        private Color? SwatchFor(Player player)
        {
            if (!ModConfig.ShowPlayerColors) return null;

            return RigLocator.TryGetSwatch(player, _playerColors, out Color color, out _)
                ? color
                : Color.white;
        }

        private Material MaterialFor(Player player)
        {
            if (!ModConfig.ShowPlayerColors) return null;

            RigLocator.TryGetSwatch(player, _playerColors, out _, out Material material);
            return material;
        }

        private static string BuildLabel(Player player)
        {
            const string invalidTag = " <color=#FF4040>Invalid Cosmetic</color>";
            bool invalid = ModConfig.ShowInvalidFlag && CosmeticUtility.IsInvalidForPlayer(player);
            string displayName = DisplayName.For(player);

            if (!ModConfig.ShowBadgeTags)
                return invalid ? displayName + invalidTag : displayName;

            List<CosmeticUtility.CosmeticInfo> badges = CosmeticUtility.GetBadgesForPlayer(player);
            if (badges.Count == 0)
                return invalid ? displayName + invalidTag : displayName;

            StringBuilder label = new StringBuilder();
            label.Append("<color=white>").Append(displayName).Append("</color>");
            if (invalid) label.Append(invalidTag);

            foreach (CosmeticUtility.CosmeticInfo badge in badges)
            {
                string hex = ColorUtility.ToHtmlStringRGBA(badge.Color);
                label.Append(" <color=#").Append(hex).Append(">\"").Append(badge.Tag).Append("\"</color>");
            }

            return label.ToString();
        }

        private int PageCount()
        {
            int count = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
                ? PhotonNetwork.CurrentRoom.PlayerCount
                : 0;

            return Mathf.Max(1, Mathf.CeilToInt(count / (float)PlayersPerPage));
        }

        public void OnPlayerEnteredRoom(Player newPlayer) => _dirty = true;

        public void OnPlayerLeftRoom(Player otherPlayer) => _dirty = true;

        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) => _dirty = true;

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) => _dirty = true;

        public void OnMasterClientSwitched(Player newMasterClient) => _dirty = true;
    }
}
