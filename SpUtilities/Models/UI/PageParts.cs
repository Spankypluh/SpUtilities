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
        public const string RowTemplateName = "Line";
        public const string TextName = "text";
        public const string SwatchName = "Swatch";
        public const string ModNameName = "ModName";
        public const string ToggleName = "Toggle";

        public static Transform FindGrid(Transform pageRoot) =>
            NameUtils.FindChildRecursive(pageRoot, GridName);

        public static Text FindHeader(Transform pageRoot) =>
            NameUtils.FindChildRecursive(pageRoot, HeaderName)?.GetComponentInChildren<Text>(true);

        public static Text FindDescription(Transform pageRoot) =>
            NameUtils.FindChildRecursive(pageRoot, DescriptionName)?.GetComponentInChildren<Text>(true);

        public static GameObject FindTemplate(Transform pageRoot)
        {
            Transform grid = FindGrid(pageRoot);
            Transform template = grid != null ? NameUtils.FindChildRecursive(grid, RowTemplateName) : null;
            template ??= NameUtils.FindChildRecursive(pageRoot, RowTemplateName);
            return template != null ? template.gameObject : null;
        }
    }
}
