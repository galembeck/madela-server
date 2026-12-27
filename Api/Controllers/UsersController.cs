using Api.DTO.Users;
using Domain.Data.Models;
using Domain.Enumerator;
using Domain.Interfaces;
using Domain.SearchParameter;
using Domain.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("users")]
[Authorize(Roles = nameof(UserRole.ADMIN))]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(403)]
public sealed class UsersController(ICurrentUser currentUser, IUserService users) : BaseController(currentUser)
{
    /// <summary>List users.</summary>
    [ProducesResponseType<PagedResult<UserResponse>>(200)]
    [HttpGet]
    public Task<PagedResult<UserResponse>> List([FromQuery] BaseSearchParameter search, CancellationToken ct) =>
        users.GetPagedAsync(search,
            x => new UserResponse(x.Id, x.Name, x.Email, x.Role, x.IsActive, x.LastAccessAt), ct: ct);

    /// <summary>Create a user.</summary>
    [ProducesResponseType<UserResponse>(201)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request,
        [FromServices] IValidator<CreateUserRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var user = await users.CreateAsync(
            new NewUser(request.Name!, request.Email!, request.Role!.Value, request.Password!), ct);
        return StatusCode(201, UserResponse.From(user));
    }

    /// <summary>Change a user's name, role or access.</summary>
    /// <remarks>Deactivating a user ends their sessions and blocks access immediately.</remarks>
    [ProducesResponseType<UserResponse>(200)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(422)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserResponse>> Update(Guid id, UpdateUserRequest request,
        [FromServices] IValidator<UpdateUserRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return UserResponse.From(await users.UpdateProfileAsync(
            id, request.Name!, request.Role!.Value, request.IsActive!.Value, CurrentUser.Id, ct));
    }
}
