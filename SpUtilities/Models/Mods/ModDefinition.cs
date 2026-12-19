using System;

namespace SpUtilities.Models.Mods
{
    internal sealed class ModDefinition
    {
        public string Name { get; }
        public bool Enabled { get; set; }

        public Action Enable { get; }
        public Action Disable { get; }
        public Action<bool> Tick { get; }

        public ModDefinition(string name, Action enable, Action disable, Action<bool> tick)
        {
            Name = string.IsNullOrEmpty(name) ? "Mod" : name;
            Enable = enable;
            Disable = disable;
            Tick = tick;
        }
    }
}
