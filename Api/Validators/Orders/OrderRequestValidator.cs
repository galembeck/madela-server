using Api.DTO.Orders;
using Domain.Services;
using FluentValidation;

namespace Api.Validators;

public sealed class OrderRequestValidator : BaseValidator<OrderRequest>
{
    public OrderRequestValidator()
    {
        RuleFor(x => x.Channel).NotNull().WithMessage("Channel is required.").IsInEnum().WithMessage("Invalid channel.");
        RuleFor(x => x.Code).NotEmpty().WithMessage("Code is required.")
            .MaximumLength(OrderRules.CodeMaxLength).WithMessage("Code must not exceed 40 characters.");
        RuleFor(x => x.OrderedOn).NotNull().WithMessage("Sale date is required.");
        RuleFor(x => x.ShipBy).NotNull().WithMessage("Shipping date is required.")
            .GreaterThanOrEqualTo(x => x.OrderedOn).WithMessage("The shipping date cannot be before the sale.");
        RuleFor(x => x.ShippingService).NotEmpty().WithMessage("Shipping service is required.")
            .MaximumLength(OrderRules.ShippingServiceMaxLength).WithMessage("Shipping service must not exceed 60 characters.");
        RuleFor(x => x.Recipient).NotEmpty().WithMessage("Recipient is required.")
            .MaximumLength(OrderRules.RecipientMaxLength).WithMessage("Recipient must not exceed 100 characters.");
        RuleFor(x => x.City).NotEmpty().WithMessage("City is required.")
            .MaximumLength(OrderRules.CityMaxLength).WithMessage("City must not exceed 100 characters.");
        RuleFor(x => x.State).NotEmpty().WithMessage("State is required.")
            .Matches("^[A-Za-z]{2}$").WithMessage("State must have two letters.");
        RuleFor(x => x.Items).NotEmpty().WithMessage("Add at least one product.")
            .Must(items => items!.Count <= OrderRules.ItemsMax).WithMessage("An order can have up to 50 products.")
            .Must(items => items!.DistinctBy(x => x?.ProductId).Count() == items!.Count)
            .WithMessage("Each product can appear only once.");
        RuleForEach(x => x.Items).NotNull().WithMessage("Invalid product.").ChildRules(item =>
        {
            item.RuleFor(x => x.ProductId).NotEmpty().WithMessage("Product is required.");
            item.RuleFor(x => x.Quantity).NotNull().WithMessage("Quantity is required.")
                .InclusiveBetween(1, OrderRules.QuantityMax).WithMessage("Quantity must be between 1 and 1000.");
        });
    }
}
