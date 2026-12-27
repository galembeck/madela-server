using Domain.Services;
using FluentValidation;

namespace Api.Validators;

internal static class UserFieldRules
{
    internal static void Email<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("E-mail is required.")
            .MaximumLength(UserRules.EmailMaxLength).WithMessage("E-mail must not exceed 254 characters.")
            .EmailAddress().WithMessage("Enter a valid e-mail.");

    internal static void Name<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("Name is required.")
            .MaximumLength(UserRules.NameMaxLength).WithMessage("Name must not exceed 100 characters.");

    internal static void NewPassword<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("Password is required.")
            .Must(UserRules.IsValidPassword).WithMessage(UserRules.PasswordMessage);

    internal static void Token<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("Refresh token is required.")
            .MaximumLength(256).WithMessage("Invalid refresh token.");

    internal static void RecoveryCode<T>(this IRuleBuilderInitial<T, string?> rule) =>
        rule.NotEmpty().WithMessage("Code is required.")
            .Must(code => code!.Trim().Length == AuthService.RecoveryCodeLength).WithMessage("The code has 6 characters.");
}
