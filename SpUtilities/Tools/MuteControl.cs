using GorillaNetworking;
using GorillaTag;
using Photon.Realtime;

namespace SpUtilities.Tools
{
    internal static class MuteControl
    {
        public static bool IsMuted(Player player)
        {
            if (player == null) return false;

            RigContainer container = RigLocator.FindContainer(player);
            return container != null && container.IsMutedFor(RigContainer.MuteReason.Manual);
        }

        public static void Toggle(Player player)
        {
            if (player == null) return;

            Set(player, !IsMuted(player));
        }

        public static void Set(Player player, bool muted)
        {
            if (player == null) return;

            bool primary = true;

            foreach (GorillaPlayerScoreboardLine line in GorillaScoreboardTotalUpdater.allScoreboardLines)
            {
                if (line == null || line.playerActorNumber != player.ActorNumber) continue;

                Apply(line, muted, primary);
                primary = false;
            }

            if (!primary) return;

            foreach (GorillaScoreBoard scoreboard in GorillaScoreboardTotalUpdater.allScoreboards)
            {
                if (scoreboard == null || scoreboard.lines == null) continue;

                foreach (GorillaPlayerScoreboardLine line in scoreboard.lines)
                {
                    if (line == null || line.playerActorNumber != player.ActorNumber) continue;

                    Apply(line, muted, true);
                    return;
                }
            }
        }

        private static void Apply(GorillaPlayerScoreboardLine line, bool muted, bool primary)
        {
            if (!primary)
            {
                line.InitializeLine();
                return;
            }

            if (line.muteButton != null)
                line.muteButton.isOn = muted;

            line.PressButton(muted, GorillaPlayerLineButton.ButtonType.Mute);
        }
    }
}
