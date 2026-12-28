using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

[JsonConverter(typeof(JsonStringEnumConverter<OrderStatus>))]
public enum OrderStatus
{
    [EnumDescription("OPEN")]
    OPEN = 1,

    [EnumDescription("SHIPPED")]
    SHIPPED = 2,

    [EnumDescription("CANCELED")]
    CANCELED = 3
}
