using System;

namespace SpUtilities;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
internal sealed class SpModAttribute : Attribute
{
    public string Name { get; }

    public int Order { get; set; }

    public SpModAttribute(string name)
    {
        Name = string.IsNullOrEmpty(name) ? "Mod" : name;
    }
}
