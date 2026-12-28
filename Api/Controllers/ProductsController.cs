using Api.Authentication;
using Api.DTO.Products;
using Domain.Enumerator;
using Domain.Interfaces;
using Domain.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("products")]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(403)]
public sealed class ProductsController(ICurrentUser currentUser, IProductService products,
    IValidator<ProductRequest> validator) : BaseController(currentUser)
{
    /// <summary>List all products, by name.</summary>
    [HttpGet]
    [RequirePermission(Permission.PRODUCTS_VIEW)]
    [ProducesResponseType<IEnumerable<ProductResponse>>(200)]
    public async Task<IEnumerable<ProductResponse>> List(CancellationToken ct) =>
        (await products.ListAsync(ct)).Select(ProductResponse.From);

    /// <summary>Get a product.</summary>
    [HttpGet("{id:guid}")]
    [RequirePermission(Permission.PRODUCTS_VIEW)]
    [ProducesResponseType<ProductResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ProductResponse> Get(Guid id, CancellationToken ct) =>
        ProductResponse.From(await products.GetByIdAsync(id, ct));

    /// <summary>Create a product.</summary>
    [HttpPost]
    [RequirePermission(Permission.PRODUCTS_EDIT)]
    [ProducesResponseType<ProductResponse>(201)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var product = await products.CreateAsync(request.ToInput(), ct);
        return CreatedAtAction(nameof(Get), new { id = product.Id }, ProductResponse.From(product));
    }

    /// <summary>Change a product or correct its stock.</summary>
    /// <remarks>Answers 409 when the product changed after the given version, for example because an order was shipped.</remarks>
    [HttpPut("{id:guid}")]
    [RequirePermission(Permission.PRODUCTS_EDIT)]
    [ProducesResponseType<ProductResponse>(200)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<ProductResponse> Update(Guid id, ProductRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return ProductResponse.From(await products.UpdateAsync(id, request.Version ?? 0, request.ToInput(), ct));
    }
}
