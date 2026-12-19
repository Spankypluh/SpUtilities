using System;

namespace SpUtilities.Models
{
    internal sealed class PageEntry
    {
        public string Root { get; }
        public string Title { get; }
        public string Description { get; }
        public Type Type { get; }
        public string Template { get; }

        public PageEntry(string root, string title, string description, Type type, string template = null)
        {
            Root = root;
            Title = title;
            Description = description;
            Type = type;
            Template = template;
        }
    }
}
