using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Pages
{
    internal class FriendsPage : MonoBehaviour, IUIPage
    {
        private const int RowsPerPage = 10;
        private const float RefreshInterval = 10f;
        private static readonly Color OnlineColor = new Color(0.35f, 0.92f, 0.45f, 1f);
        private static readonly Color OfflineColor = new Color(0.92f, 0.32f, 0.32f, 1f);

        private readonly List<FriendRow> _rows = [];
        private readonly List<FriendBackendController.Friend> _friends = [];

        private ExpandController _expand;
        private PageChrome _chrome;
        private Transform _grid;
        private GameObject _template;
        private bool _ready;
        private bool _subscribed;
        private bool _dirty = true;
        private float _refreshTimer;
        private int _page;

        public void Initialize(GameObject uiObject, ExpandController expand)
        {
            _expand = expand;
            _chrome = new PageChrome(transform);
            _grid = PageParts.FindGrid(transform);
            _template = PageParts.FindTemplate(transform);

            _ready = _grid != null && _template != null;
            if (!_ready)
            {
                Logging.Warning($"'{name}' page has no Grid or Line template");
                return;
            }

            if (_template.activeSelf)
                _template.SetActive(false);

            Subscribe();
            RequestRefresh();
        }

        public void OnEnable()
        {
            _dirty = true;
            Subscribe();
            RequestRefresh();
        }

        public void OnDestroy() => Unsubscribe();

        public void Update()
        {
            if (!_ready) return;

            Subscribe();

            if (_expand == null || (!_expand.IsMirror && !_expand.IsOpen))
            {
                _dirty = true;
                return;
            }

            _refreshTimer += Time.deltaTime;
            if (_refreshTimer >= RefreshInterval)
            {
                _refreshTimer = 0f;
                RequestRefresh();
            }

            if (!_dirty) return;

            _dirty = false;
            Refresh();
        }

        public void Move(int delta)
        {
            int pageCount = PageCount(_friends.Count);
            if (pageCount <= 1) return;

            _page = ((_page + delta) % pageCount + pageCount) % pageCount;
            Refresh();
        }

        public void Activate() { }

        private void Refresh()
        {
            List<FriendBackendController.Friend> visible = VisibleFriends();
            int pageCount = PageCount(visible.Count);
            _page = Mathf.Clamp(_page, 0, pageCount - 1);

            _chrome.SetDescription(Describe(visible.Count, pageCount));

            int start = _page * RowsPerPage;
            int rowCount = Mathf.Min(RowsPerPage, Mathf.Max(0, visible.Count - start));
            EnsureRows(rowCount);

            for (int i = 0; i < rowCount; i++)
            {
                FriendBackendController.Friend friend = visible[start + i];
                FriendRow row = _rows[i];

                row.SetName(ResolveFriendName(friend));
                ApplyStatus(row, friend);
                row.SetActive(true);
            }

            for (int i = rowCount; i < _rows.Count; i++)
                _rows[i].SetActive(false);
        }

        private List<FriendBackendController.Friend> VisibleFriends()
        {
            List<FriendBackendController.Friend> visible = new List<FriendBackendController.Friend>(_friends.Count);
            for (int i = 0; i < _friends.Count; i++)
            {
                FriendBackendController.Friend friend = _friends[i];
                if (friend?.Presence == null) continue;
                visible.Add(friend);
            }

            visible.Sort(CompareFriends);
            return visible;
        }

        private static int CompareFriends(FriendBackendController.Friend left, FriendBackendController.Friend right)
        {
            bool leftOnline = IsOnline(left);
            bool rightOnline = IsOnline(right);
            if (leftOnline != rightOnline) return leftOnline ? -1 : 1;

            string leftName = FriendDisplayName(left);
            string rightName = FriendDisplayName(right);
            return string.Compare(leftName, rightName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOnline(FriendBackendController.Friend friend)
        {
            string roomId = friend?.Presence?.RoomId;
            return !string.IsNullOrEmpty(roomId);
        }

        private static string FriendDisplayName(FriendBackendController.Friend friend)
        {
            string name = friend?.Presence?.UserName;
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();

            string linkId = friend?.Presence?.FriendLinkId;
            if (string.IsNullOrEmpty(linkId)) return string.Empty;

            return FriendNameResolver.TryGetName(linkId, out string resolved) ? resolved : linkId;
        }

        private string ResolveFriendName(FriendBackendController.Friend friend)
        {
            string name = friend?.Presence?.UserName;
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();

            string linkId = friend?.Presence?.FriendLinkId;
            if (string.IsNullOrEmpty(linkId)) return string.Empty;

            if (FriendNameResolver.TryGetName(linkId, out string resolved))
                return resolved;

            FriendNameResolver.Resolve(linkId, MarkDirty);
            return linkId;
        }

        private void MarkDirty() => _dirty = true;

        private static void ApplyStatus(FriendRow row, FriendBackendController.Friend friend)
        {
            string roomId = friend?.Presence?.RoomId;
            if (string.IsNullOrEmpty(roomId))
            {
                row.SetStatus("Status: Offline", OfflineColor);
                return;
            }

            row.SetStatus($"Status: Online | Room: \"{roomId}\"", OnlineColor);
        }

        private string Describe(int friendCount, int pageCount)
        {
            string count = friendCount == 1 ? "1 friend" : $"{friendCount} friends";
            if (pageCount <= 1) return count;
            return $"{count}  ·  page {_page + 1}/{pageCount}";
        }

        private void EnsureRows(int count)
        {
            while (_rows.Count < count)
            {
                GameObject instance = Instantiate(_template, _grid);
                instance.SetActive(false);
                _rows.Add(new FriendRow(instance.transform));
            }
        }

        private static int PageCount(int friendCount) =>
            Mathf.Max(1, Mathf.CeilToInt(friendCount / (float)RowsPerPage));

        private void Subscribe()
        {
            if (_subscribed) return;

            FriendSystem system = FriendSystem.Instance;
            if (system == null) return;

            system.OnFriendListRefresh += HandleFriendsRefresh;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;

            FriendSystem system = FriendSystem.Instance;
            if (system != null)
                system.OnFriendListRefresh -= HandleFriendsRefresh;

            _subscribed = false;
        }

        private void RequestRefresh()
        {
            FriendSystem system = FriendSystem.Instance;
            if (system == null) return;

            system.RefreshFriendsList();
        }

        private void HandleFriendsRefresh(List<FriendBackendController.Friend> friendsList)
        {
            _friends.Clear();
            if (friendsList != null)
            {
                for (int i = 0; i < friendsList.Count; i++)
                    _friends.Add(friendsList[i]);
            }

            _dirty = true;
        }
    }
}
