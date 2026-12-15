using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace SpUtilities;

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
        new BadgeDefinition("LBADE.", "Finger Painter", new Color(1f, 0.9f, 0.1f)),
        new BadgeDefinition("LBANI.", "AAC",           new Color(0.6f, 0.2f, 1f)),
        new BadgeDefinition("LBAAD.", "Admin Badge",   new Color(0.75f, 0.75f, 0.75f)),
    };

    private static FieldInfo _ownedCosmeticsField;
    private static FieldInfo _initializedField;

    public static CosmeticInfo? GetCosmeticsForPlayer(Player player)
    {
        if (player == null) return null;
        return player.IsLocal ? DetectLocal() : DetectRemote(player);
    }

    private static CosmeticInfo? DetectLocal()
    {
        CosmeticsController controller = CosmeticsController.instance;
        if (controller == null) return null;

        StringBuilder unlocked = new StringBuilder();
        if (controller.unlockedCosmetics != null)
        {
            foreach (CosmeticsController.CosmeticItem item in controller.unlockedCosmetics)
            {
                if (!item.isNullItem && !string.IsNullOrEmpty(item.itemName))
                    unlocked.Append(item.itemName);
            }
        }

        return Resolve(unlocked.ToString(), controller.currentWornSet);
    }

    private static CosmeticInfo? DetectRemote(Player player)
    {
        VRRig rig = RigLocator.FindRig(player);
        if (rig == null || !IsCosmeticsInitialized(rig)) return null;

        HashSet<string> owned = ReadOwnedCosmetics(rig);
        string ownedConcat = owned != null && owned.Count > 0 ? string.Concat(owned) : string.Empty;

        return Resolve(ownedConcat, rig.cosmeticSet ?? CosmeticsController.CosmeticSet.EmptySet);
    }

    private static CosmeticInfo? Resolve(string ownedConcat, CosmeticsController.CosmeticSet worn)
    {
        CosmeticInfo? fallback = null;

        foreach (BadgeDefinition badge in Badges)
        {
            if (IsEquipped(worn, badge.ItemId))
                return badge.Info;

            if (!fallback.HasValue && ownedConcat.Contains(badge.ItemId))
                fallback = badge.Info;
        }

        return fallback;
    }

    private static bool IsEquipped(CosmeticsController.CosmeticSet worn, string itemId)
    {
        if (worn?.items == null) return false;

        foreach (CosmeticsController.CosmeticItem item in worn.items)
        {
            if (item.isNullItem || string.IsNullOrEmpty(item.itemName)) continue;
            if (item.itemName == itemId || item.itemName.Contains(itemId))
                return true;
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
