namespace Api.DTO.Auth;

/// <param name="RefreshToken">Refresh token from the last login or refresh.</param>
public sealed record RefreshRequest(string? RefreshToken);

/// <param name="RefreshToken">Refresh token of the session to end.</param>
public sealed record RevokeRequest(string? RefreshToken);

/// <param name="Email">E-mail of the account.</param>
public sealed record PasswordRecoveryRequest(string? Email);

/// <param name="Email">E-mail of the account.</param>
/// <param name="Code">The 6-character code sent by e-mail.</param>
public sealed record VerifyRecoveryCodeRequest(string? Email, string? Code);

/// <param name="Email">E-mail of the account.</param>
/// <param name="Code">The 6-character code sent by e-mail.</param>
/// <param name="Password">New password: 8 to 256 characters with at least one number.</param>
public sealed record RecoverPasswordRequest(string? Email, string? Code, string? Password);
