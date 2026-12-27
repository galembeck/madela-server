using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    [EnumDescription("ADMIN")]
    ADMIN = 1,

    [EnumDescription("FINANCE")]
    FINANCE = 2,

    [EnumDescription("PRODUCTION")]
    PRODUCTION = 3
}
