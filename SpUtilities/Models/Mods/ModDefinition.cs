using System;

namespace SpUtilities.Models.Mods
{
    internal sealed class ModDefinition
    {
        public string Name { get; }
        public bool Enabled { get; set; }
        public bool HasToggle { get; }

        public Action Enable { get; }
        public Action Disable { get; }
        public Action<bool> Tick { get; }

        public ModDefinition(string name, Action enable, Action disable, Action<bool> tick, bool hasToggle)
        {
            Name = string.IsNullOrEmpty(name) ? "Mod" : name;
            Enable = enable;
            Disable = disable;
            Tick = tick;
            HasToggle = hasToggle;
        }
    }
}
