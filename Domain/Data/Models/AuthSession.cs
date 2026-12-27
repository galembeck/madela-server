using Domain.Entities;

namespace Domain.Data.Models;

public sealed record AuthSession(User User, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);
