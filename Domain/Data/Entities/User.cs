using System.Text.Json.Serialization;

namespace Domain.Entities;

public sealed class User : BaseEntity
{
    public required string Name { get; set; }
    public required string Email { get; init; }
    public UserRole Role { get; set; } = UserRole.Production;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastAccessAt { get; set; }

    [JsonIgnore]
    public string PasswordHash { get; set; } = null!;

    [JsonIgnore]
    public string? RecoveryCodeHash { get; set; }

    [JsonIgnore]
    public DateTimeOffset? RecoveryCodeExpiresAt { get; set; }

    [JsonIgnore]
    public int RecoveryAttempts { get; set; }
}
