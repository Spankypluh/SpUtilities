using Photon.Pun;
using SpUtilities.Models.Mods;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities.Behaviours
{
    internal class ModRunner : MonoBehaviour
    {
        private ExpandController _expand;

        public void Initialize(ExpandController expand)
        {
            _expand = expand;

            PhotonNetwork.AddCallbackTarget(RoomDiagnostics.Instance);

            ModRegistry.RegisterDefaults();
            ModRegistry.RestoreSaved();
        }

        public void Update()
        {
            RoomDiagnostics.Instance.Tick();
            ServerAnnounce.Tick();
            ModRegistry.Tick(IsBrowsing());
        }

        private bool IsBrowsing() =>
            _expand != null && _expand.IsOpen && ModConfig.EffectivePlacement == UiPlacement.Forearm;
    }
}
