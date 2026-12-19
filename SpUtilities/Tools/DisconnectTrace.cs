using GorillaLocomotion;
using HarmonyLib;
using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class DisconnectTrace
    {
        private static Harmony _harmony;

        public static void Apply()
        {
            if (_harmony != null) return;

            _harmony = new Harmony(PluginInfo.GUID + ".disconnecttrace");

            PatchTarget(typeof(PhotonNetwork), "Disconnect");
            PatchTarget(LookupType("NetworkSystemPUN"), "ReturnToSinglePlayer");
        }

        private static void PatchTarget(Type type, string method)
        {
            if (type == null)
            {
                Logging.Warning("[NET] trace target missing: " + method);
                return;
            }

            MethodInfo target = AccessTools.Method(type, method);
            if (target == null)
            {
                Logging.Warning("[NET] trace target missing: " + type.Name + "." + method);
                return;
            }

            _harmony.Patch(target, prefix: new HarmonyMethod(typeof(DisconnectTrace), nameof(Prefix)));
        }

        private static Type LookupType(string name)
        {
            try
            {
                return AccessTools.TypeByName(name);
            }
            catch
            {
                return null;
            }
        }

        private static void Prefix()
        {
            try
            {
                StringBuilder line = new StringBuilder();
                line.Append("[NET] leave call state=").Append(PhotonNetwork.NetworkClientState);
                line.Append(" inRoom=").Append(PhotonNetwork.InRoom);
                line.Append(' ').Append(RoomDiagnostics.Instance.JoinAgeText);
                line.Append(" pos=").Append(PositionText());
                line.Append(" via ").Append(DescribeFrames());
                Logging.Info(line.ToString());
            }
            catch (Exception exception)
            {
                Logging.Warning("[NET] leave trace failed: " + exception.Message);
            }
        }

        private static string PositionText()
        {
            GTPlayer player = GTPlayer.Instance;
            if (player == null || player.headCollider == null) return "n/a";

            Vector3 position = player.headCollider.transform.position;
            return position.x.ToString("F1") + "," + position.y.ToString("F1") + "," + position.z.ToString("F1");
        }

        private static string DescribeFrames()
        {
            StackTrace trace = new StackTrace(1, false);
            List<string> all = [];
            List<string> keep = [];

            for (int i = 0; i < trace.FrameCount && all.Count < 32; i++)
            {
                StackFrame frame = trace.GetFrame(i);
                MethodBase method = frame != null ? frame.GetMethod() : null;
                if (method == null) continue;

                Type declaring = method.DeclaringType;
                string owner = declaring != null && declaring.FullName != null ? declaring.FullName : method.Name;
                string entry = owner + "." + method.Name;

                all.Add(entry);
                if (!IsNoise(owner)) keep.Add(entry);
            }

            List<string> source = keep.Count > 0 ? keep : all;
            if (source.Count > 8) source.RemoveRange(8, source.Count - 8);

            return source.Count > 0 ? string.Join(" <- ", source) : "unknown";
        }

        private static bool IsNoise(string owner)
        {
            return owner.StartsWith("SpUtilities")
                || owner.StartsWith("HarmonyLib")
                || owner.StartsWith("System.")
                || owner.StartsWith("Photon.")
                || owner.StartsWith("ExitGames.")
                || owner.StartsWith("Unity")
                || owner.StartsWith("BepInEx");
        }
    }
}
