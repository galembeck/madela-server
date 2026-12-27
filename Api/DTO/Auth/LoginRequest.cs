namespace Api.DTO.Auth;

/// <param name="Email">E-mail of the account.</param>
/// <param name="Password">Password, up to 256 characters.</param>
public sealed record LoginRequest(string? Email, string? Password);
