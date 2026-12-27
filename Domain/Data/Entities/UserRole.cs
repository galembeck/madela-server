using System.Text.Json.Serialization;

namespace Domain.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    Admin = 1,
    Finance = 2,
    Production = 3
}
