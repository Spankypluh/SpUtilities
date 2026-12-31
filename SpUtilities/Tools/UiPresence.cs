using Photon.Realtime;
using SpUtilities.Behaviours.Networking;
using SpUtilities.Models.UI;

namespace SpUtilities.Tools
{
    internal static class UiPresence
    {
        private const string SpankyUiPropertyKey = "SpankyVRC";
        private const string SpankyUiPresenceKey = "SpankyVRC_Present";

        public static Symbols IconFor(Player player)
        {
            if (player == null) return Symbols.None;

            if (player.IsLocal || NetworkedUI.IsPeer(player))
                return Symbols.SpUI;

            if (HasSpankyUi(player))
                return Symbols.UI;

            return Symbols.None;
        }

        private static bool HasSpankyUi(Player player)
        {
            if (player.CustomProperties == null) return false;

            return player.CustomProperties.ContainsKey(SpankyUiPropertyKey)
                || player.CustomProperties.ContainsKey(SpankyUiPresenceKey);
        }
    }
}
