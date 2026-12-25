using BepInEx;
using SpUtilities.Behaviours;
using SpUtilities.Tools;
using UnityEngine;

namespace SpUtilities
{
    [BepInPlugin(PluginInfo.GUID, PluginInfo.Name, PluginInfo.Version)]
    internal class Plugin : BaseUnityPlugin
    {
        public void Awake()
        {
            ModConfig.Bind(Config);
            DisconnectTrace.Apply();
            QuestNotify.Apply();
            MothershipNotify.Apply();
            GorillaTagger.OnPlayerSpawned(OnPlayerSpawned);
        }

        private static void OnPlayerSpawned()
        {
            if (UiBootstrap.Instance != null) return;

            GameObject root = new GameObject(PluginInfo.Name, typeof(UiBootstrap));
            Object.DontDestroyOnLoad(root);
        }
    }
}
