using SpUtilities.Tools;
using UnityEngine;
using UnityEngine.UI;

namespace SpUtilities.Models.UI
{
    internal static class PageParts
    {
        public const string GridName = "Grid";
        public const string HeaderName = "Header";
        public const string DescriptionName = "Description";
        public const string PageNumberName = "PageNumber";
        public const string RowTemplateName = "Line";
        public const string TextName = "text";
        public const string SwatchName = "Swatch";
        public const string SpeakerName = "Speaker";
        public const string IconName = "Icon";
        public const string UnderTextName = "UnderText";
        public const string ModNameName = "ModName";
        public const string ToggleName = "Toggle";

        public static Transform FindGrid(Transform pageRoot) =>
            FindDirect(pageRoot, GridName) ?? NameUtils.FindChildRecursive(pageRoot, GridName);

        public static Text FindHeader(Transform pageRoot) =>
            (FindDirect(pageRoot, HeaderName) ?? NameUtils.FindChildRecursive(pageRoot, HeaderName))?.GetComponentInChildren<Text>(true);

        public static Text FindDescription(Transform pageRoot) =>
            (FindDirect(pageRoot, DescriptionName) ?? NameUtils.FindChildRecursive(pageRoot, DescriptionName))?.GetComponentInChildren<Text>(true);

        public static Text FindPageNumber(Transform pageRoot) =>
            (FindDirect(pageRoot, PageNumberName) ?? NameUtils.FindChildRecursive(pageRoot, PageNumberName))?.GetComponentInChildren<Text>(true);

        public static GameObject FindTemplate(Transform pageRoot)
        {
            Transform grid = FindGrid(pageRoot);
            Transform template = grid != null
                ? FindDirect(grid, RowTemplateName) ?? NameUtils.FindChildRecursive(grid, RowTemplateName)
                : null;
            template ??= NameUtils.FindChildRecursive(pageRoot, RowTemplateName);
            return template != null ? template.gameObject : null;
        }

        private static Transform FindDirect(Transform parent, string name)
        {
            if (parent == null) return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (NameUtils.NamesEqual(child.name, name)) return child;
            }

            return null;
        }
    }
}
