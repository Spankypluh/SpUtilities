using GorillaTag;
using GorillaTag.CosmeticSystem;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class RigLocator
    {
        public static VRRig LocalRig =>
            GorillaTagger.hasInstance && GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null
                ? GorillaTagger.Instance.offlineVRRig
                : null;

        public static Transform LocalHead
        {
            get
            {
                if (!GorillaTagger.hasInstance || GorillaTagger.Instance == null) return null;
                Collider head = GorillaTagger.Instance.headCollider;
                return head == null ? null : head.transform;
            }
        }

        public static VRRig FindRig(Player player)
        {
            if (player == null) return null;
            if (player.IsLocal) return LocalRig;

            foreach (RigContainer container in ActiveContainers())
            {
                if (container == null || container.Rig == null) continue;
                if (container.Creator != null && container.Creator.ActorNumber == player.ActorNumber)
                    return container.Rig;
            }

            return null;
        }

        public static RigContainer FindContainer(Player player)
        {
            if (player == null) return null;

            foreach (RigContainer container in ActiveContainers())
            {
                if (container == null || container.Creator == null) continue;
                if (container.Creator.ActorNumber == player.ActorNumber)
                    return container;
            }

            return null;
        }

        public static void CollectPlayerColors(IDictionary<int, Color> into)
        {
            into.Clear();

            foreach (RigContainer container in ActiveContainers())
            {
                if (container == null || container.Rig == null || container.Creator == null) continue;
                into[container.Creator.ActorNumber] = container.Rig.playerColor;
            }
        }

        public static bool TryGetPlayerColor(Player player, IDictionary<int, Color> colors, out Color color)
        {
            color = Color.white;
            if (player == null) return false;

            if (player.IsLocal)
            {
                VRRig local = LocalRig;
                if (local != null)
                {
                    color = local.playerColor;
                    return true;
                }
            }

            return colors != null && colors.TryGetValue(player.ActorNumber, out color);
        }

        public static bool TryGetSwatch(Player player, IDictionary<int, Color> colors, out Color color, out Material material)
        {
            color = Color.white;
            material = null;
            if (player == null) return false;

            VRRig rig = FindRig(player);
            if (rig == null)
                return TryGetPlayerColor(player, colors, out color);

            int index = rig.setMatIndex;

            material = index > 0
                && rig.materialsToChangeTo != null
                && index < rig.materialsToChangeTo.Length
                ? rig.materialsToChangeTo[index]
                : rig.scoreboardMaterial;

            color = index == 0
                ? rig.playerColor
                : material != null ? material.color : rig.playerColor;

            if (color.a < 0.1f) color.a = 1f;

            return true;
        }

        public static bool TryGetLocalLeftForearm(out Transform bone)
        {
            bone = null;

            VRRig rig = LocalRig;
            if (TryGetBone(rig, GTHardCodedBones.EBone.forearm_L, out bone)) return true;

            if (GorillaTagger.hasInstance && GorillaTagger.Instance != null
                && GorillaTagger.Instance.leftHandTransform != null)
            {
                bone = GorillaTagger.Instance.leftHandTransform;
                return true;
            }

            return false;
        }

        public static bool TryGetLeftForearm(Player player, out Transform bone)
        {
            bone = null;

            VRRig rig = FindRig(player);
            if (rig == null || rig.transform == null) return false;

            if (TryGetBone(rig, GTHardCodedBones.EBone.forearm_L, out bone)) return true;
            if (TryGetBone(rig, GTHardCodedBones.EBone.hand_L, out bone)) return true;

            bone = rig.transform;
            return true;
        }

        private static bool TryGetBone(VRRig rig, GTHardCodedBones.EBone eBone, out Transform bone)
        {
            bone = null;
            if (rig == null) return false;
            if (!GTHardCodedBones.TryGetBoneXforms(rig, out Transform[] xforms, out _)) return false;

            return GTHardCodedBones.TryGetBoneXform(xforms, eBone, out bone) && bone != null;
        }

        private static IEnumerable<RigContainer> ActiveContainers()
        {
            IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
            if (containers == null) yield break;

            foreach (RigContainer container in containers)
                yield return container;
        }
    }
}
