using Photon.Realtime;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class DisplayName
    {
        public static string For(Player player)
        {
            if (player == null) return string.Empty;

            try
            {
                string visible = VisibleName(player);
                return KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags)
                    ? visible
                    : player.DefaultName;
            }
            catch
            {
                return player.NickName;
            }
        }

        private static string VisibleName(Player player)
        {
            VRRig rig = RigLocator.FindRig(player);
            if (rig != null && !string.IsNullOrEmpty(rig.playerNameVisible))
                return rig.playerNameVisible;

            return player.NickName;
        }
    }
}
