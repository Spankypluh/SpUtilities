using HarmonyLib;
using SpUtilities.Behaviours;
using SpUtilities.Models;

namespace SpUtilities.Tools
{
    [HarmonyPatch(typeof(ProgressionController), nameof(ProgressionController.ReportQuestComplete))]
    internal static class QuestNotify
    {
        private static Harmony _harmony;

        public static void Apply()
        {
            _harmony = new Harmony(PluginInfo.GUID + ".questnotify");
            _harmony.PatchAll(typeof(QuestNotify).Assembly);
        }

        private static void Postfix(int questId, bool isDaily)
        {
            MessageMenu.Instance?.Show("You completed a quest", ResolveName(questId, isDaily), NotificationKind.Quest);
        }

        private static string ResolveName(int questId, bool isDaily)
        {
            try
            {
                RotatingQuest quest = SIProgression.Instance?.questSourceList?.GetQuestById(questId);
                if (quest != null && !string.IsNullOrEmpty(quest.questName))
                    return quest.questName;
            }
            catch
            {
            }

            return isDaily ? "Daily quest" : "Weekly quest";
        }
    }
}
