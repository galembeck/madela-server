using Api.Authentication;
using Api.DTO.Orders;
using Domain.Enumerator;
using Domain.Interfaces;
using Domain.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("orders")]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(403)]
public sealed class OrdersController(ICurrentUser currentUser, IOrderService orders,
    IValidator<OrderRequest> validator) : BaseController(currentUser)
{
    /// <summary>List all open orders, the most urgent first.</summary>
    /// <remarks>The situation shares the stock among the orders, starting with the ones that must ship first.</remarks>
    [HttpGet]
    [RequirePermission(Permission.ORDERS_VIEW)]
    [ProducesResponseType<IEnumerable<OrderResponse>>(200)]
    public async Task<IEnumerable<OrderResponse>> List(CancellationToken ct) =>
        (await orders.ListOpenAsync(ct)).Select(OrderResponse.From);

    /// <summary>List the products to produce.</summary>
    /// <remarks>Products whose stock does not cover the open orders plus the minimum.</remarks>
    [HttpGet("demands")]
    [RequirePermission(Permission.ORDERS_VIEW)]
    [ProducesResponseType<IEnumerable<ProductDemandResponse>>(200)]
    public async Task<IEnumerable<ProductDemandResponse>> Demands(CancellationToken ct) =>
        (await orders.ListDemandsAsync(ct)).Select(ProductDemandResponse.From);

    /// <summary>Get an order, open or not.</summary>
    [HttpGet("{id:guid}")]
    [RequirePermission(Permission.ORDERS_VIEW)]
    [ProducesResponseType<OrderResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<OrderResponse> Get(Guid id, CancellationToken ct) =>
        OrderResponse.From(await orders.GetByIdAsync(id, ct));

    /// <summary>Create an order.</summary>
    [HttpPost]
    [RequirePermission(Permission.ORDERS_EDIT)]
    [ProducesResponseType<OrderResponse>(201)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<ActionResult<OrderResponse>> Create(OrderRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var order = OrderResponse.From(await orders.CreateAsync(request.ToInput(), ct));
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    /// <summary>Change an open order.</summary>
    [HttpPut("{id:guid}")]
    [RequirePermission(Permission.ORDERS_EDIT)]
    [ProducesResponseType<OrderResponse>(200)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<OrderResponse> Update(Guid id, OrderRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return OrderResponse.From(await orders.UpdateAsync(id, request.ToInput(), ct));
    }

    /// <summary>Mark an open order as shipped and take its pieces out of the stock.</summary>
    /// <remarks>Answers 422, changing nothing, when there is not enough stock.</remarks>
    [HttpPost("{id:guid}/ship")]
    [RequirePermission(Permission.ORDERS_EDIT)]
    [ProducesResponseType<OrderResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<OrderResponse> Ship(Guid id, CancellationToken ct) =>
        OrderResponse.From(await orders.ShipAsync(id, ct));

    /// <summary>Cancel an open order. The stock does not change.</summary>
    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(Permission.ORDERS_EDIT)]
    [ProducesResponseType<OrderResponse>(200)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<OrderResponse> Cancel(Guid id, CancellationToken ct) =>
        OrderResponse.From(await orders.CancelAsync(id, ct));
}
