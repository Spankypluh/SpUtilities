using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Collections.Generic;

namespace SpUtilities.Tools
{
    internal static class FriendNameResolver
    {
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly HashSet<string> Pending = new HashSet<string>(StringComparer.Ordinal);

        public static bool TryGetName(string userId, out string name)
        {
            name = null;
            if (string.IsNullOrEmpty(userId)) return false;
            return Names.TryGetValue(userId, out name) && !string.IsNullOrWhiteSpace(name);
        }

        public static void Resolve(string userId, Action onResolved)
        {
            if (string.IsNullOrEmpty(userId)) return;
            if (Names.ContainsKey(userId) || Pending.Contains(userId)) return;
            if (!PlayFabClientAPI.IsClientLoggedIn()) return;

            Pending.Add(userId);
            PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest
            {
                PlayFabId = userId
            }, result =>
            {
                string display = result?.AccountInfo?.TitleInfo?.DisplayName;
                if (!string.IsNullOrWhiteSpace(display))
                {
                    Complete(userId, StripSuffix(display), onResolved);
                    return;
                }

                ResolveProfile(userId, onResolved);
            }, _ =>
            {
                ResolveProfile(userId, onResolved);
            });
        }

        private static void ResolveProfile(string userId, Action onResolved)
        {
            PlayFabClientAPI.GetPlayerProfile(new GetPlayerProfileRequest
            {
                PlayFabId = userId,
                ProfileConstraints = new PlayerProfileViewConstraints
                {
                    ShowDisplayName = true
                }
            }, result =>
            {
                string display = result?.PlayerProfile?.DisplayName;
                Complete(userId, StripSuffix(display), onResolved);
            }, _ =>
            {
                Pending.Remove(userId);
            });
        }

        private static void Complete(string userId, string name, Action onResolved)
        {
            Pending.Remove(userId);
            if (string.IsNullOrWhiteSpace(name)) return;

            Names[userId] = name.Trim();
            onResolved?.Invoke();
        }

        private static string StripSuffix(string display)
        {
            if (string.IsNullOrEmpty(display)) return string.Empty;
            if (display.Length <= 4) return display;

            for (int i = display.Length - 4; i < display.Length; i++)
            {
                if (!char.IsDigit(display[i]))
                    return display;
            }

            return display.Substring(0, display.Length - 4);
        }
    }
}
