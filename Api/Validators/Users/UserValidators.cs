using Api.DTO.Users;
using FluentValidation;

namespace Api.Validators;

public sealed class CreateUserRequestValidator : BaseValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Name).Name();
        RuleFor(x => x.Email).Email();
        RuleFor(x => x.Role).NotNull().WithMessage("Role is required.").IsInEnum().WithMessage("Invalid role.");
        RuleFor(x => x.Password).NewPassword();
    }
}

public sealed class UpdateUserRequestValidator : BaseValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Name).Name();
        RuleFor(x => x.Role).NotNull().WithMessage("Role is required.").IsInEnum().WithMessage("Invalid role.");
        RuleFor(x => x.IsActive).NotNull().WithMessage("Status is required.");
    }
}
