using System.Text.Json.Serialization;
using Domain.Util;

namespace Domain.Enumerator;

[JsonConverter(typeof(JsonStringEnumConverter<WoodSpecies>))]
public enum WoodSpecies
{
    [EnumDescription("TEAK")]
    TEAK = 1,

    [EnumDescription("PINE")]
    PINE = 2
}
