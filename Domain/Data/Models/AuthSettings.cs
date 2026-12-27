namespace Domain.Data.Models;

public sealed record AuthSettings
{
    public int RefreshTokenDays { get; init; } = 7;
    public int RecoveryCodeMinutes { get; init; } = 10;
    public int RecoveryMaxAttempts { get; init; } = 5;

    public bool IsValid() => RefreshTokenDays is >= 1 and <= 90 &&
        RecoveryCodeMinutes is >= 2 and <= 60 && RecoveryMaxAttempts is >= 1 and <= 10;
}
