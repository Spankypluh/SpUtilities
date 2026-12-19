using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class NameUtils
    {
        public static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;

            StringBuilder builder = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;

                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (category == UnicodeCategory.Format || category == UnicodeCategory.OtherNotAssigned) continue;

                builder.Append(c);
            }
            return builder.ToString();
        }

        public static bool NamesEqual(string a, string b)
        {
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
            return string.Equals(Normalize(a), Normalize(b), StringComparison.OrdinalIgnoreCase);
        }

        public static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null || string.IsNullOrEmpty(name)) return null;
            if (NamesEqual(parent.name, name)) return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        public static Transform FindChildRecursive(Transform parent, Func<string, bool> nameMatches)
        {
            if (parent == null || nameMatches == null) return null;
            if (nameMatches(parent.name)) return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildRecursive(parent.GetChild(i), nameMatches);
                if (found != null) return found;
            }
            return null;
        }
    }
}
