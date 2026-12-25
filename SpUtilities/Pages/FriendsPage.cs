using GorillaNetworking;
using PlayFab;
using PlayFab.ClientModels;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using SpUtilities.Models.UI;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Pages
{
    internal class FriendsPage : MonoBehaviour, IUIPage
    {
        private const int RowsPerPage = 10;
        private const float RefreshInterval = 10f;

        private readonly List<GameObject> _rows = [];
        private readonly List<FriendBackendController.Friend> _friends = [];
        private readonly Dictionary<string, string> _names = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _pending = new HashSet<string>(StringComparer.Ordinal);

        private ExpandController _expand;
        private PageChrome _chrome;
        private Transform _grid;
        private GameObject _template;
        private bool _ready;
        private bool _subscribed;
        private bool _dirty = true;
        private float _refreshTimer;
        private int _page;
        private int _cursor;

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
            int count = _friends.Count;
            if (count == 0) return;

            _cursor = ((_cursor + delta) % count + count) % count;
            Refresh();
        }

        public void Activate()
        {
            int count = _friends.Count;
            if (count == 0) return;

            if (_cursor >= count) _cursor = 0;

            FriendBackendController.FriendPresence presence = _friends[_cursor].Presence;
            string roomId = presence?.RoomId;
            if (string.IsNullOrEmpty(roomId)) return;
            if (NetworkSystem.Instance != null && roomId == NetworkSystem.Instance.RoomName) return;

            if (GorillaComputer.instance != null)
                GorillaComputer.instance.roomToJoin = roomId;

            PhotonNetworkController.Instance?.AttemptToJoinSpecificRoom(
                roomId,
                presence.IsPublic.GetValueOrDefault(false)
                    ? JoinType.FriendStationPublic
                    : JoinType.FriendStationPrivate);
        }

        private void Refresh()
        {
            _friends.Sort(CompareFriends);
            if (_friends.Count == 0) _cursor = 0;
            else _cursor = Mathf.Clamp(_cursor, 0, _friends.Count - 1);

            _page = _cursor / RowsPerPage;
            int pageCount = PageCount();
            _chrome.SetDescription(Describe(pageCount));

            int start = _page * RowsPerPage;
            int count = Mathf.Min(RowsPerPage, Mathf.Max(0, _friends.Count - start));
            EnsureRows(count);

            for (int i = 0; i < count; i++)
            {
                int index = start + i;
                FriendBackendController.Friend friend = _friends[index];
                Transform row = _rows[i].transform;
                string roomId = friend.Presence.RoomId;
                bool online = !string.IsNullOrEmpty(roomId);

                SetText(row, "Name", (index == _cursor ? "> " : "  ") + FriendName(friend));
                SetText(row, "Status", online
                    ? $"Status: <color=green>Online</color> | Room: \"{roomId}\""
                    : "Status: <color=red>Offline</color>");

                row.gameObject.SetActive(true);
            }

            for (int i = count; i < _rows.Count; i++)
                _rows[i].SetActive(false);
        }

        private int CompareFriends(FriendBackendController.Friend left, FriendBackendController.Friend right)
        {
            bool leftOnline = IsOnline(left);
            bool rightOnline = IsOnline(right);
            if (leftOnline != rightOnline) return leftOnline ? -1 : 1;

            return string.Compare(FriendName(left), FriendName(right), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOnline(FriendBackendController.Friend friend) =>
            !string.IsNullOrEmpty(friend?.Presence?.RoomId);

        private string FriendName(FriendBackendController.Friend friend)
        {
            string name = friend?.Presence?.UserName;
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();

            string id = friend?.Presence?.FriendLinkId;
            if (string.IsNullOrEmpty(id)) return string.Empty;

            if (_names.TryGetValue(id, out string cached)) return cached;

            ResolveName(id);
            return id;
        }

        private void ResolveName(string id)
        {
            if (_pending.Contains(id) || !PlayFabClientAPI.IsClientLoggedIn()) return;
            _pending.Add(id);

            PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest
            {
                PlayFabId = id
            }, result =>
            {
                string display = result?.AccountInfo?.TitleInfo?.DisplayName;
                if (!string.IsNullOrWhiteSpace(display))
                {
                    CacheName(id, display);
                    return;
                }

                ResolveProfile(id);
            }, _ => ResolveProfile(id));
        }

        private void ResolveProfile(string id)
        {
            PlayFabClientAPI.GetPlayerProfile(new GetPlayerProfileRequest
            {
                PlayFabId = id,
                ProfileConstraints = new PlayerProfileViewConstraints
                {
                    ShowDisplayName = true
                }
            }, result => CacheName(id, result?.PlayerProfile?.DisplayName), _ => _pending.Remove(id));
        }

        private void CacheName(string id, string display)
        {
            _pending.Remove(id);
            if (string.IsNullOrWhiteSpace(display)) return;

            display = display.Trim();
            if (display.Length > 4)
            {
                int tail = display.Length - 4;
                bool numeric = true;
                for (int i = tail; i < display.Length; i++)
                {
                    if (!char.IsDigit(display[i]))
                    {
                        numeric = false;
                        break;
                    }
                }

                if (numeric) display = display.Substring(0, tail);
            }

            _names[id] = display;
            _dirty = true;
        }

        private string Describe(int pageCount)
        {
            string count = _friends.Count == 1 ? "1 friend" : $"{_friends.Count} friends";
            if (pageCount <= 1) return count;
            return $"{count}  ·  page {_page + 1}/{pageCount}";
        }

        private int PageCount() =>
            Mathf.Max(1, Mathf.CeilToInt(_friends.Count / (float)RowsPerPage));

        private void EnsureRows(int count)
        {
            while (_rows.Count < count)
            {
                GameObject instance = Instantiate(_template, _grid);
                instance.SetActive(false);
                _rows.Add(instance);
            }
        }

        private static void SetText(Transform row, string name, string value)
        {
            Text text = FindText(row, name);
            if (text != null)
                text.text = value;
        }

        private static Text FindText(Transform row, string name)
        {
            Transform node = NameUtils.FindChildRecursive(row, name);
            if (node == null) return null;

            return node.GetComponent<Text>() ?? node.GetComponentInChildren<Text>(true);
        }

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

        private static void RequestRefresh() => FriendSystem.Instance?.RefreshFriendsList();

        private void HandleFriendsRefresh(List<FriendBackendController.Friend> list)
        {
            _friends.Clear();
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i]?.Presence != null)
                        _friends.Add(list[i]);
                }
            }

            _dirty = true;
        }
    }
}
