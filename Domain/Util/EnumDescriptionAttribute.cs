namespace Domain.Util;

/// <summary>Describes an enum value.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class EnumDescriptionAttribute(string description) : Attribute
{
    public string Description { get; } = description;
}
