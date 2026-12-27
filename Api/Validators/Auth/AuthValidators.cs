using Api.DTO.Auth;
using Domain.Services;
using FluentValidation;

namespace Api.Validators;

public sealed class LoginRequestValidator : BaseValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required.")
            .MaximumLength(UserRules.PasswordMaxLength).WithMessage("Password must not exceed 256 characters.");
    }
}

public sealed class RefreshRequestValidator : BaseValidator<RefreshRequest>
{
    public RefreshRequestValidator() => RuleFor(x => x.RefreshToken).Token();
}

public sealed class RevokeRequestValidator : BaseValidator<RevokeRequest>
{
    public RevokeRequestValidator() => RuleFor(x => x.RefreshToken).Token();
}

public sealed class PasswordRecoveryRequestValidator : BaseValidator<PasswordRecoveryRequest>
{
    public PasswordRecoveryRequestValidator() => RuleFor(x => x.Email).Email();
}

public sealed class VerifyRecoveryCodeRequestValidator : BaseValidator<VerifyRecoveryCodeRequest>
{
    public VerifyRecoveryCodeRequestValidator()
    {
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Code).RecoveryCode();
    }
}

public sealed class RecoverPasswordRequestValidator : BaseValidator<RecoverPasswordRequest>
{
    public RecoverPasswordRequestValidator()
    {
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Code).RecoveryCode();
        RuleFor(x => x.Password).NewPassword();
    }
}
