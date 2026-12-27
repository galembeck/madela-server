using System.Text.Json.Serialization;

namespace Domain.Entities;

/// <summary>One signed-in session. Only the hash is stored, and using a token soft-deletes it.</summary>
public sealed class RefreshToken : BaseEntity
{
    public required Guid UserId { get; init; }

    [JsonIgnore]
    public required string TokenHash { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
