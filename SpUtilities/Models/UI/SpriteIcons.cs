using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal static class SpriteIcons
    {
        private const string IconChildName = "Icon";

        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<Symbols, string> SymbolKeys = new Dictionary<Symbols, string>();

        public static Sprite Get(string name) => ContentLoader.FindSprite(name);

        public static Sprite Get(Symbols symbol) => Get(KeyOf(symbol));

        public static string KeyOf(Symbols symbol)
        {
            if (SymbolKeys.TryGetValue(symbol, out string key)) return key;

            FieldInfo field = typeof(Symbols).GetField(symbol.ToString());
            SpriteKeyAttribute attribute = field != null ? field.GetCustomAttribute<SpriteKeyAttribute>() : null;
            key = attribute?.Key ?? string.Empty;

            SymbolKeys[symbol] = key;
            return key;
        }

        public static void Apply(Image image, Symbols symbol) => Apply(image, KeyOf(symbol));

        public static void Apply(Transform host, Symbols symbol) => Apply(host, KeyOf(symbol));

        public static void Apply(Image image, string name)
        {
            if (image == null) return;

            Sprite sprite = Get(name);
            if (sprite == null)
            {
                WarnOnce(name);
                image.enabled = false;
                return;
            }

            image.sprite = sprite;
            image.enabled = true;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        public static void Apply(Transform host, string name)
        {
            if (host == null) return;

            Image image = FindIcon(host) ?? CreateIcon(host);
            Apply(image, name);
        }

        private static Image FindIcon(Transform host)
        {
            for (int i = 0; i < host.childCount; i++)
            {
                Transform child = host.GetChild(i);
                if (string.Equals(child.name, IconChildName, StringComparison.OrdinalIgnoreCase))
                    return child.GetComponent<Image>();
            }

            return null;
        }

        private static Image CreateIcon(Transform host)
        {
            GameObject created = new GameObject(IconChildName, typeof(RectTransform));
            RectTransform rect = created.GetComponent<RectTransform>();
            rect.SetParent(host, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = created.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private static void WarnOnce(string name)
        {
            if (name == null || !Warned.Add(name)) return;

            Logging.Warning($"no sprite named '{name}' in the bundle, icon stays hidden");
        }
    }
}
