using BepInEx.Logging;

namespace SpUtilities.Tools
{
    internal static class Logging
    {
        private static readonly ManualLogSource Source = Logger.CreateLogSource(PluginInfo.Name);

        public static void Error(object message) => Source.LogError(message);

        public static void Warning(object message) => Source.LogWarning(message);

        public static void Info(object message) => Source.LogInfo(message);
    }
}
