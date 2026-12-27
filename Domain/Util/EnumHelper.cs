using System.Reflection;

namespace Domain.Util;

public static class EnumHelper
{
    /// <summary>The text of <see cref="EnumDescriptionAttribute"/>, or the value's own name when it has none.</summary>
    public static string GetDescription(this Enum value)
    {
        var name = value.ToString();
        return value.GetType().GetField(name)?.GetCustomAttribute<EnumDescriptionAttribute>()?.Description ?? name;
    }
}
