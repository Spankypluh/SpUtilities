using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;

namespace SpUtilities.Tools
{
    internal static class RoomUtility
    {
        private const string GameModeProperty = "gameMode";
        private const string NotInRoomMessage = "Not currently connected to a room";

        private static readonly Dictionary<string, string> RegionLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["us"] = "(NA)",
            ["usw"] = "(US)",
            ["eu"] = "(EU)",
        };

        private static readonly (string Contains, string Label)[] GamemodeLabels =
        {
            ("MODDED_SuperCasual", "(M)(S) Casual"),
            ("MODDED_SuperInfect", "(M)(S) Infection"),
            ("MODDED_Casual", "(M) Casual"),
            ("MODDED_Infection", "(M) Infection"),
            ("MODDED_Paintbrawl", "(M) Paintbrawl"),
            ("MODDED_Guardian", "(M) Guardian"),
            ("SuperCasual", "(S) Casual"),
            ("SuperInfect", "(S) Infection"),
            ("Casual", "Casual"),
            ("Infection", "Infection"),
            ("Paintbrawl", "Paintbrawl"),
            ("Guardian", "Guardian"),
        };

        public static string GetRoomInfo(Room room)
        {
            if (!IsInRoom(room))
                return NotInRoomMessage;

            int maxPlayers = room.MaxPlayers;
            int playerCount = NetworkSystem.Instance?.RoomPlayerCount ?? room.PlayerCount;

            return
                $"Room Id: {GetRoomId(room)} ({playerCount}/{maxPlayers}) | Region: {GetRegion()} | GameMode: {GetGamemode(room)} | Queue: {GetQueue(room)}";
        }

        public static string GetQueue(Room room)
        {
            if (!IsInRoom(room))
                return "None";

            if (GorillaComputer.instance == null)
                return "Unknown";

            return string.IsNullOrEmpty(GorillaComputer.instance.currentQueue)
                ? "Unknown"
                : GorillaComputer.instance.currentQueue;
        }

        public static string GetRegion()
        {
            string region = PhotonNetwork.CloudRegion ?? string.Empty;
            region = region.Replace("/*", string.Empty).Trim().ToLowerInvariant();

            if (RegionLabels.TryGetValue(region, out string label))
                return label;

            return string.IsNullOrEmpty(region) ? "(??)" : $"({region.ToUpperInvariant()})";
        }

        public static string GetRoomId(Room room)
        {
            if (!IsInRoom(room))
                return "Not In Room";

            return room.Name;
        }

        public static string GetGamemode(Room room)
        {
            if (!IsInRoom(room))
                return "None";

            if (TryGetGameModeProperty(room, out string modeStr))
                return FormatGamemode(modeStr);

            if (GorillaComputer.instance != null)
                return GorillaComputer.instance.currentGameMode.Value;

            return "Unknown";
        }

        private static bool IsInRoom(Room room) =>
            room != null && PhotonNetwork.InRoom;

        private static bool TryGetGameModeProperty(Room room, out string modeStr)
        {
            modeStr = null;

            if (room?.CustomProperties == null) return false;
            if (!room.CustomProperties.TryGetValue(GameModeProperty, out object modeObj) || modeObj == null)
                return false;

            modeStr = modeObj.ToString();
            return !string.IsNullOrEmpty(modeStr);
        }

        private static string FormatGamemode(string modeStr)
        {
            foreach ((string contains, string label) in GamemodeLabels)
            {
                if (modeStr.Contains(contains))
                    return label;
            }

            return modeStr;
        }
    }
}
