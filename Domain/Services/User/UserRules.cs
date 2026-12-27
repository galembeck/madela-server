namespace Domain.Services;

public static class UserRules
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 256;
    public const string PasswordMessage = "Password must have 8 to 256 characters and at least one number.";

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static bool IsValidPassword(string? password) =>
        password is { Length: >= PasswordMinLength and <= PasswordMaxLength } && password.Any(char.IsAsciiDigit);
}
