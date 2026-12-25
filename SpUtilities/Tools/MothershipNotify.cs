using GorillaNetworking;
using HarmonyLib;
using SpUtilities.Behaviours;
using SpUtilities.Models;
using UnityEngine;

namespace SpUtilities.Tools
{
    [HarmonyPatch]
    internal static class MothershipNotify
    {
        private const float AutoMuteCooldown = 900f;

        private static Harmony _harmony;
        private static float _lastAutoMute;

        public static void Apply()
        {
            _harmony = new Harmony(PluginInfo.GUID + ".mothershipnotify");
            _harmony.PatchAll(typeof(MothershipNotify));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayFabAuthenticator), "ShowMothershipAuthErrorMessage")]
        private static void AuthError(string errorMessage, string errorCode, string traceId)
        {
            string message = string.IsNullOrEmpty(errorCode) ? errorMessage : $"{errorMessage} (code {errorCode})";
            if (!string.IsNullOrEmpty(traceId))
                message += $" [{traceId}]";

            MessageMenu.Instance?.Show("Mothership", message, NotificationKind.Mothership);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GorillaComputer), "AutomuteScreen")]
        private static void AutoMuted()
        {
            float now = Time.realtimeSinceStartup;
            if (now - _lastAutoMute < AutoMuteCooldown) return;
            _lastAutoMute = now;

            MessageMenu.Instance?.Show("Mothership", "You were auto-muted for microphone noise.", NotificationKind.Mothership);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GorillaComputer), "NameWarningScreen")]
        private static void NameWarning()
        {
            MessageMenu.Instance?.Show("Mothership", "You received a name warning.", NotificationKind.Mothership);
        }
    }
}
