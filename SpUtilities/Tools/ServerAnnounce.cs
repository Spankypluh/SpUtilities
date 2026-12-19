using SpUtilities.Behaviours;
using SpUtilities.Models;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class ServerAnnounce
    {
        private static AnnouncementManager _manager;
        private static FieldInfo _dataField;
        private static bool _resolved;
        private static bool _wasActive;

        public static void Tick()
        {
            if (!_resolved)
            {
                _manager = Object.FindFirstObjectByType<AnnouncementManager>();
                if (_manager == null) return;

                _dataField = typeof(AnnouncementManager).GetField(
                    "_announcementData", BindingFlags.NonPublic | BindingFlags.Instance);
                _resolved = true;
            }

            bool active = _manager._announcementActive;
            if (active && !_wasActive)
                Announce();

            _wasActive = active;
        }

        private static void Announce()
        {
            if (_dataField == null) return;
            if (_dataField.GetValue(_manager) is not SAnnouncementData data) return;

            string message = string.IsNullOrEmpty(data.Message) ? data.AnnouncementTitle : data.Message;
            if (string.IsNullOrEmpty(message)) return;

            MessageMenu.Instance?.Show("Server message", message, NotificationKind.Warn);
        }
    }
}
