using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Pages
{
    internal class Scoreboard : MonoBehaviour, IInRoomCallbacks, IUIPage
    {
        private const int PlayersPerPage = 10;
        private const float RefreshInterval = 1f;
        private const float IconInterval = 0.25f;
        private const string InvalidTag = " <color=#FF4040>Invalid Cosmetic</color>";

        private static readonly Color ArrowIdle = new Color(0.92f, 0.92f, 0.92f, 1f);
        private static readonly Color ArrowMuted = new Color(0.9f, 0.25f, 0.25f, 1f);

        private readonly Dictionary<int, Color> _playerColors = [];
        private readonly PageBuilder _builder = PageBuilder.Create();

        private ExpandController _expand;
        private PageView _view;
        private PageChrome _chrome;
        private Text _pageNumber;
        private bool _ready;
        private bool _dirty = true;
        private float _refreshTimer;
        private float _iconTimer;
        private int _page;
        private int _arrowRow;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;
            _view = new PageView(transform);
            _chrome = new PageChrome(transform);

            _ready = _view.IsReady;
            _pageNumber = PageParts.FindPageNumber(transform);
            if (_pageNumber != null)
                _pageNumber.gameObject.SetActive(false);

            if (!_ready)
            {
                Logging.Warning($"'{name}' page has no Grid or Line template");
                return;
            }

            if (_pageNumber == null)
                Logging.Warning("'Scoreboard' page has no PageNumber text");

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
            _iconTimer += Time.deltaTime;

            if (_iconTimer >= IconInterval)
            {
                _iconTimer = 0f;
                _view.RefreshIcons();
                ShowArrow();
            }

            if (!_dirty && _refreshTimer < RefreshInterval) return;

            _refreshTimer = 0f;
            _dirty = false;
            Refresh();
        }

        public void Move(int delta) => StepArrow(delta);

        public void Activate()
        {
            Player target = ArrowPlayer();
            if (target == null || target.IsLocal) return;

            MuteControl.Toggle(target);
        }

        private void StepArrow(int delta)
        {
            int total = CurrentPlayers().Length;
            if (total == 0) return;

            int index = _page * PlayersPerPage + _arrowRow + delta;
            index = ((index % total) + total) % total;

            _page = index / PlayersPerPage;
            _arrowRow = index % PlayersPerPage;
            Refresh();
        }

        private void ShowArrow()
        {
            int count = _view.LineCount;
            if (count == 0) return;

            _arrowRow = Mathf.Clamp(_arrowRow, 0, count - 1);
            bool muted = MuteControl.IsMuted(ArrowPlayer());
            _view.ShowArrow(_arrowRow, muted ? ArrowMuted : ArrowIdle);
        }

        private Player ArrowPlayer()
        {
            Player[] players = CurrentPlayers();
            int index = _page * PlayersPerPage + _arrowRow;

            return index >= 0 && index < players.Length ? players[index] : null;
        }

        private void Refresh()
        {
            Player[] players = CurrentPlayers();
            int pageCount = PageCount(players.Length);
            _page = Mathf.Clamp(_page, 0, pageCount - 1);

            _chrome.SetDescription(Describe(pageCount));
            UpdatePageNumber(pageCount);
            RigLocator.CollectPlayerColors(_playerColors);

            _builder.Clear();

            int start = _page * PlayersPerPage;
            for (int i = 0; i < PlayersPerPage; i++)
            {
                int index = start + i;
                if (index >= players.Length) break;

                Player player = players[index];
                string label = BuildLabel(player);
                bool hasSwatch = TrySwatch(player, out Color? swatch, out Material material);

                _builder.AddSwatchLine(
                    () => label,
                    () => hasSwatch ? swatch : null,
                    () => material,
                    () => VoiceState.For(player));
            }

            _view.SetLines(_builder.Lines);

            ShowArrow();
        }

        private static Player[] CurrentPlayers() =>
            PhotonNetwork.InRoom ? PhotonNetwork.PlayerList : Array.Empty<Player>();

        private static int PageCount() => PageCount(CurrentPlayers().Length);

        private static int PageCount(int playerCount) =>
            Mathf.Max(1, Mathf.CeilToInt(playerCount / (float)PlayersPerPage));

        private void UpdatePageNumber(int pageCount)
        {
            if (_pageNumber == null) return;

            bool multi = pageCount > 1;
            if (_pageNumber.gameObject.activeSelf != multi)
                _pageNumber.gameObject.SetActive(multi);

            if (!multi) return;

            string value = $"{_page + 1}/{pageCount}";
            if (!string.Equals(_pageNumber.text, value, StringComparison.Ordinal))
                _pageNumber.text = value;
        }

        private string Describe(int pageCount)
        {
            string info = RoomUtility.GetRoomInfo(PhotonNetwork.CurrentRoom);
            if (pageCount <= 1) return $"{info} ";

            return $"{info}  ·  page {_page + 1}/{pageCount}";
        }

        private bool TrySwatch(Player player, out Color? swatch, out Material material)
        {
            swatch = null;
            material = null;

            if (!ModConfig.ShowPlayerColors) return false;

            bool found = RigLocator.TryGetSwatch(player, _playerColors, out Color color, out material);
            swatch = found ? color : Color.white;
            return true;
        }

        private static string BuildLabel(Player player)
        {
            string displayName = DisplayName.For(player);
            bool invalid = ModConfig.ShowInvalidFlag && CosmeticUtility.IsInvalidForPlayer(player);

            if (!ModConfig.ShowBadgeTags)
                return invalid ? displayName + InvalidTag : displayName;

            List<CosmeticUtility.CosmeticInfo> badges = CosmeticUtility.GetBadgesForPlayer(player);
            if (badges.Count == 0)
                return invalid ? displayName + InvalidTag : displayName;

            StringBuilder label = new StringBuilder();
            label.Append("<color=white>").Append(displayName).Append("</color>");
            if (invalid) label.Append(InvalidTag);

            foreach (CosmeticUtility.CosmeticInfo badge in badges)
            {
                string hex = ColorUtility.ToHtmlStringRGBA(badge.Color);
                label.Append(" <color=#").Append(hex).Append(">\"").Append(badge.Tag).Append("\"</color>");
            }

            return label.ToString();
        }

        public void OnPlayerEnteredRoom(Player newPlayer) => _dirty = true;

        public void OnPlayerLeftRoom(Player otherPlayer) => _dirty = true;

        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) => _dirty = true;

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) => _dirty = true;

        public void OnMasterClientSwitched(Player newMasterClient) => _dirty = true;

        public void OnLeftRoom()
        {
            _page = 0;
            _arrowRow = 0;
            _dirty = true;
        }
    }
}
