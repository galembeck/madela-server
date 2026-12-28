using Api.DTO.Products;
using Domain.Services;
using FluentValidation;

namespace Api.Validators;

public sealed class ProductRequestValidator : BaseValidator<ProductRequest>
{
    public ProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.")
            .MaximumLength(ProductRules.NameMaxLength).WithMessage("Name must not exceed 100 characters.");
        RuleFor(x => x.PhotoUrl).MaximumLength(ProductRules.PhotoUrlMaxLength).WithMessage("Photo address is too long.")
            .Must(IsHttps).WithMessage("The photo address must start with https://.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhotoUrl));
        RuleFor(x => x.Stock).NotNull().WithMessage("Stock is required.")
            .InclusiveBetween(0, ProductRules.StockMax).WithMessage("Stock must be between 0 and 100000.");
        RuleFor(x => x.MinimumStock).NotNull().WithMessage("Minimum stock is required.")
            .InclusiveBetween(0, ProductRules.StockMax).WithMessage("Minimum stock must be between 0 and 100000.");
        RuleFor(x => x.WoodSpecies).IsInEnum().WithMessage("Invalid wood.")
            .NotNull().When(x => x.WoodArea != null, ApplyConditionTo.CurrentValidator)
            .WithMessage("Choose the wood for this area.");
        RuleFor(x => x.WoodArea)
            .NotNull().When(x => x.WoodSpecies != null, ApplyConditionTo.CurrentValidator)
            .WithMessage("Enter the wood area.")
            .GreaterThan(0).WithMessage("Wood area must be greater than zero.")
            .LessThanOrEqualTo(ProductRules.WoodAreaMax).WithMessage("Wood area must not exceed 100.");
    }

    private static bool IsHttps(string? address) =>
        Uri.TryCreate(address?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
