using ExitGames.Client.Photon;
using Photon.Realtime;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours.Networking
{
    internal sealed class NetworkPlayer : MonoBehaviour
    {
        public Player Player { get; private set; }

        private RemoteUI _ui;
        private bool _hasState;
        private bool _open;
        private int _page;
        private int _selection;
        private bool _modOn;

        public void Initialize(Player player) => Player = player;

        public void ApplyState(Hashtable properties)
        {
            if (properties == null) return;

            _open = properties.TryGetValue(NetworkedUI.KeyOpen, out object open) && open is int openValue && openValue == 1;
            _page = properties.TryGetValue(NetworkedUI.KeyPage, out object page) && page is int pageValue ? pageValue : 0;
            _selection = properties.TryGetValue(NetworkedUI.KeySelection, out object selection) && selection is int selectionValue ? selectionValue : 0;
            _modOn = properties.TryGetValue(NetworkedUI.KeyModOn, out object modOn) && modOn is int modOnValue && modOnValue == 1;
            _hasState = true;

            Apply();
        }

        public void Reconcile(bool mirrorEnabled)
        {
            if (!mirrorEnabled)
            {
                DestroyUi();
                return;
            }

            if (_ui == null)
                Apply();
        }

        private void Apply()
        {
            if (!_hasState) return;

            if (_ui == null)
            {
                if (!ModConfig.MirrorRemoteUi) return;
                if (Player == null || !RigLocator.TryGetLeftForearm(Player, out Transform forearm)) return;

                _ui = RemoteUI.Create(forearm, Player, _open);
                if (_ui == null) return;
            }

            _ui.SetOpen(_open);
            _ui.ApplyPage(_page);
            _ui.ApplySelection(_selection);
            _ui.ApplyModOn(_modOn);
        }

        private void DestroyUi()
        {
            if (_ui == null) return;

            Destroy(_ui.gameObject);
            _ui = null;
        }

        private void OnDestroy() => DestroyUi();
    }
}
