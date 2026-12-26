using System;

namespace SpUtilities.Models.UI
{
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class SpriteKeyAttribute : Attribute
    {
        public string Key { get; }

        public SpriteKeyAttribute(string key) => Key = key;
    }
}
