using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

/// <summary>What an open order waits for. IN_PRODUCTION is only used once production batches exist.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OrderSituation>))]
public enum OrderSituation
{
    [EnumDescription("READY")]
    READY = 1,

    [EnumDescription("IN_PRODUCTION")]
    IN_PRODUCTION = 2,

    [EnumDescription("MISSING_BATCH")]
    MISSING_BATCH = 3
}
