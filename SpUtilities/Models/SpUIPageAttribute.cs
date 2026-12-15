using System;

namespace SpUtilities;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class SpUIPageAttribute : Attribute
{
    public int Order { get; set; }

    public string Name { get; }

    public string Template { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public SpUIPageAttribute(string name)
    {
        Name = name;
    }
}
