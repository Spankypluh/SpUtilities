using GorillaNetworking;
using SpUtilities.Models.Mods;

namespace SpUtilities.Mods
{
    [SpMod("No Join Triggers", Order = 80)]
    internal static class NoJoinTriggers
    {
        private static void Enable() => GorillaNetworkJoinTrigger.DisableTriggerJoins();

        private static void Disable() => GorillaNetworkJoinTrigger.EnableTriggerJoins();
    }
}
