using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.XR;

namespace SpUtilities;

[SpUIPage("PageTemp", Order = 0, Title = "Scoreboard", Description = "Players in this room.")]
public class Scoreboard : MonoBehaviour, IInRoomCallbacks, IUIComponent
{
    private const int PlayersPerPage = 10;
    private const float RefreshInterval = 1f;

    private readonly Dictionary<int, Color> _playerColors = [];
    private readonly PageBuilder _builder = PageBuilder.Create();

    private readonly PressDetector _leftGrip = new();
    private readonly PressDetector _rightGrip = new();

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
            Logging.Warning($"'{name}' page is missing its Grid or Line template, so it stays empty.");
            return;
        }

        PhotonNetwork.AddCallbackTarget(this);
    }

    public void OnEnable() => _dirty = true;

    public void OnDestroy() => PhotonNetwork.RemoveCallbackTarget(this);

    public void Update()
    {
        if (!_ready) return;

        if (_expand == null || !_expand.IsOpen)
        {
            _leftGrip.Release();
            _rightGrip.Release();
            _dirty = true;
            return;
        }

        if (_leftGrip.Pressed(ControllerInput.GripHeld(XRNode.LeftHand)))
            ChangePage(1);

        if (_rightGrip.Pressed(ControllerInput.GripHeld(XRNode.RightHand)))
            ChangePage(-1);

        _refreshTimer += Time.deltaTime;
        if (!_dirty && _refreshTimer < RefreshInterval) return;

        _refreshTimer = 0f;
        _dirty = false;
        Refresh();
    }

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
            _builder.AddSwatchLine(() => BuildLabel(player), () => SwatchFor(player));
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

        return RigLocator.TryGetPlayerColor(player, _playerColors, out Color color)
            ? color
            : Color.white;
    }

    private static string BuildLabel(Player player)
    {
        if (!ModConfig.ShowBadgeTags)
            return player.NickName;

        CosmeticUtility.CosmeticInfo? cosmetic = CosmeticUtility.GetCosmeticsForPlayer(player);
        if (!cosmetic.HasValue) return player.NickName;

        string tagColor = ColorUtility.ToHtmlStringRGBA(cosmetic.Value.Color);
        return $"<color=white>{player.NickName}</color> <color=#{tagColor}>{cosmetic.Value.Tag}</color>";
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
