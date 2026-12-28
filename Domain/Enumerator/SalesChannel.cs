using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

[JsonConverter(typeof(JsonStringEnumConverter<SalesChannel>))]
public enum SalesChannel
{
    [EnumDescription("NUVEMSHOP")]
    NUVEMSHOP = 1,

    [EnumDescription("MERCADO_LIVRE")]
    MERCADO_LIVRE = 2,

    [EnumDescription("SHOPEE")]
    SHOPEE = 3,

    [EnumDescription("SHEIN")]
    SHEIN = 4
}
