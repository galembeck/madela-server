namespace Api.DTO.Auth;

/// <param name="AccessToken">Access token for Bearer authentication.</param>
/// <param name="ExpiresAtUtc">Access token expiration time in UTC.</param>
/// <param name="RefreshToken">Single-use token that gets a new pair from /auth/refresh.</param>
/// <param name="RefreshTokenExpiresAtUtc">Refresh token expiration time in UTC.</param>
public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc,
    string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
