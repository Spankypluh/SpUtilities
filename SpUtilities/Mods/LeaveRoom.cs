using Photon.Pun;
using SpUtilities.Models.Mods;
using System;

namespace SpUtilities.Mods
{
    [SpMod("Leave Room", Order = 10, HasToggle = false)]
    internal static class LeaveRoom
    {
        private static bool _requested;

        private static void Enable() => _requested = false;

        private static void Disable() => _requested = false;

        private static void Tick(bool uiOpen)
        {
            if (PhotonNetwork.InRoom)
            {
                if (!_requested)
                {
                    _requested = true;
                    PhotonNetwork.Disconnect();
                }

                return;
            }

            SetSelf(false);
        }

        private static void SetSelf(bool enabled)
        {
            for (int i = 0; i < ModRegistry.All.Count; i++)
            {
                ModDefinition mod = ModRegistry.All[i];
                if (!string.Equals(mod.Name, "Leave Room", StringComparison.Ordinal)) continue;

                ModRegistry.SetEnabled(mod, enabled);
                return;
            }
        }
    }
}
