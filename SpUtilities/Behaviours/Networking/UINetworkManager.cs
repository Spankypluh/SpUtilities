using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace SpUtilities;

public class UINetworkManager : MonoBehaviour, IInRoomCallbacks
{
    private const string ModKey = "spui_mod";
    private const string OpenKey = "spui_open";
    private const float ReconcileInterval = 0.5f;

    private readonly Dictionary<int, RemoteUI> _remoteUIs = [];
    private readonly List<int> _staleIds = [];

    private ExpandController _expand;
    private bool _lastOpenState;
    private bool _modPropSet;
    private float _reconcileTimer;

    public void Awake() => PhotonNetwork.AddCallbackTarget(this);

    public void Initialize(ExpandController expand) => _expand = expand;

    public void OnDestroy()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
        RemoveAllRemoteUIs();
    }

    public void OnUiStateChanged(bool isOpen) => PushOpenState(isOpen);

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
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { ModKey, true } });

            if (_expand != null)
                PushOpenState(_expand.IsOpen);
        }

        if (!HasMod(PhotonNetwork.LocalPlayer) || !ModConfig.MirrorRemoteUi)
        {
            RemoveAllRemoteUIs();
            return;
        }

        _reconcileTimer += Time.deltaTime;
        if (_reconcileTimer < ReconcileInterval) return;

        _reconcileTimer = 0f;
        Reconcile();
    }

    private void PushOpenState(bool isOpen)
    {
        if (!PhotonNetwork.InRoom || isOpen == _lastOpenState) return;
        if (PhotonNetwork.LocalPlayer == null) return;

        _lastOpenState = isOpen;
        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { OpenKey, isOpen } });
    }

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
            TryCreateRemoteUI(player);
    }

    private void TryCreateRemoteUI(Player player)
    {
        if (player == null || !ModConfig.MirrorRemoteUi) return;
        if (!HasMod(PhotonNetwork.LocalPlayer)) return;
        if (_remoteUIs.ContainsKey(player.ActorNumber) || !HasMod(player)) return;
        if (!RigLocator.TryGetLeftForearm(player, out Transform forearm)) return;

        RemoteUI ui = RemoteUI.Create(forearm, IsOpen(player));
        if (ui != null)
            _remoteUIs[player.ActorNumber] = ui;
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
        _lastOpenState = false;
        _reconcileTimer = 0f;
    }

    private static bool HasMod(Player player)
        => player != null
            && player.CustomProperties != null
            && player.CustomProperties.TryGetValue(ModKey, out object value)
            && value is bool hasMod
            && hasMod;

    private static bool IsOpen(Player player)
        => player.CustomProperties != null
            && player.CustomProperties.TryGetValue(OpenKey, out object value)
            && value is bool isOpen
            && isOpen;

    public void OnPlayerEnteredRoom(Player newPlayer) => TryCreateRemoteUI(newPlayer);

    public void OnPlayerLeftRoom(Player otherPlayer) => RemoveRemoteUI(otherPlayer.ActorNumber);

    public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (targetPlayer == null || targetPlayer.IsLocal) return;

        if (changedProps.TryGetValue(OpenKey, out object openValue) && openValue is bool isOpen
            && _remoteUIs.TryGetValue(targetPlayer.ActorNumber, out RemoteUI ui) && ui != null)
        {
            ui.SetOpen(isOpen);
        }

        if (changedProps.TryGetValue(ModKey, out object modValue) && modValue is bool hasMod)
        {
            if (hasMod)
                TryCreateRemoteUI(targetPlayer);
            else
                RemoveRemoteUI(targetPlayer.ActorNumber);
        }
    }

    public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) { }

    public void OnMasterClientSwitched(Player newMasterClient) { }
}
