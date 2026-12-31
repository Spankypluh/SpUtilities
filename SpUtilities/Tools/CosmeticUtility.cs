using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class CosmeticUtility
    {
        public readonly struct CosmeticInfo
        {
            public readonly string Tag;
            public readonly Color Color;

            public CosmeticInfo(string tag, Color color)
            {
                Tag = tag;
                Color = color;
            }
        }

        private sealed class BadgeDefinition
        {
            public readonly string ItemId;
            public readonly CosmeticInfo Info;

            public BadgeDefinition(string itemId, string title, Color color)
            {
                ItemId = itemId;
                Info = new CosmeticInfo(title, color);
            }
        }

        private static readonly BadgeDefinition[] Badges =
        {
            new BadgeDefinition("LBAAK.", "Mod Stick",     new Color(0.55f, 0.3f, 0.1f)),
            new BadgeDefinition("LMAPY.", "Fire Stick",    new Color(1f, 0.55f, 0f)),
            new BadgeDefinition("LBAGS.", "Illustrator",   new Color(0.65f, 0.5f, 1f)),
            new BadgeDefinition("LBADE.", "FP",             new Color(1f, 0.9f, 0.1f)),
            new BadgeDefinition("LBANI.", "AAC",           new Color(0.6f, 0.2f, 1f)),
            new BadgeDefinition("LBARJ.", "Community Ribbon",          new Color(0.6f, 0.2f, 1f)),
			new BadgeDefinition("LBAAD.", "Admin Badge",   new Color(0.75f, 0.75f, 0.75f)),
        };

        private static FieldInfo _ownedCosmeticsField;
        private static FieldInfo _initializedField;

        public static List<CosmeticInfo> GetBadgesForPlayer(Player player)
        {
            List<CosmeticInfo> badges = [];
            if (player == null) return badges;

            if (player.IsLocal)
            {
                CosmeticsController controller = CosmeticsController.instance;
                if (controller == null) return badges;

                StringBuilder unlocked = new StringBuilder();
                if (controller.unlockedCosmetics != null)
                {
                    foreach (CosmeticsController.CosmeticItem item in controller.unlockedCosmetics)
                    {
                        if (!item.isNullItem && !string.IsNullOrEmpty(item.itemName))
                            unlocked.Append(item.itemName);
                    }
                }

                Collect(unlocked.ToString(), controller.currentWornSet, null, badges);
                return badges;
            }

            VRRig rig = RigLocator.FindRig(player);
            if (rig == null || !IsCosmeticsInitialized(rig)) return badges;

            HashSet<string> owned = ReadOwnedCosmetics(rig);
            string ownedConcat = owned != null && owned.Count > 0 ? string.Concat(owned) : string.Empty;

            Collect(ownedConcat, rig.cosmeticSet ?? CosmeticsController.CosmeticSet.EmptySet, rig, badges);
            return badges;
        }

        public static bool IsInvalidForPlayer(Player player)
        {
            if (player == null || player.IsLocal) return false;

            return IsInvalidCosmetic(RigLocator.FindRig(player));
        }

        public static bool IsInvalidCosmetic(VRRig rig)
        {
            if (rig == null || rig.inTryOnRoom || rig.isOfflineVRRig) return false;
            if (CosmeticsController.instance == null || !IsCosmeticsInitialized(rig)) return false;

            HashSet<string> owned = ReadOwnedCosmetics(rig);
            string ownedConcat = owned != null && owned.Count > 0 ? string.Concat(owned) : string.Empty;

            CosmeticsController.CosmeticSet worn = rig.cosmeticSet ?? CosmeticsController.CosmeticSet.EmptySet;
            if (worn.items == null) return false;

            foreach (CosmeticsController.CosmeticItem cosmetic in worn.items)
            {
                if (cosmetic.isNullItem || string.IsNullOrEmpty(cosmetic.itemName)) continue;
                if (!ownedConcat.Contains(cosmetic.itemName)) return true;
                if (!rig.IsItemAllowed(cosmetic.itemName)) return true;
            }

            return false;
        }

        private static void Collect(string ownedConcat, CosmeticsController.CosmeticSet worn, VRRig rig, List<CosmeticInfo> into)
        {
            foreach (BadgeDefinition badge in Badges)
            {
                if (IsEquipped(worn, badge.ItemId, rig) || ownedConcat.Contains(badge.ItemId))
                    into.Add(badge.Info);
            }
        }

        private static bool IsEquipped(CosmeticsController.CosmeticSet worn, string itemId, VRRig rig)
        {
            if (worn?.items == null) return false;

            foreach (CosmeticsController.CosmeticItem item in worn.items)
            {
                if (item.isNullItem || string.IsNullOrEmpty(item.itemName)) continue;
                if (item.itemName == itemId || item.itemName.Contains(itemId))
                    return rig == null || rig.IsItemAllowed(itemId);
            }

            return false;
        }

        private static HashSet<string> ReadOwnedCosmetics(VRRig rig)
        {
            try
            {
                _ownedCosmeticsField ??= typeof(VRRig).GetField("_playerOwnedCosmetics", BindingFlags.Instance | BindingFlags.NonPublic);
                return _ownedCosmeticsField?.GetValue(rig) as HashSet<string>;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsCosmeticsInitialized(VRRig rig)
        {
            try
            {
                _initializedField ??= typeof(VRRig).GetField("initializedCosmetics", BindingFlags.Instance | BindingFlags.NonPublic);
                return _initializedField?.GetValue(rig) is true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
