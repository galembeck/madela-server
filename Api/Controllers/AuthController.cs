using Api.Authentication;
using Api.DTO.Auth;
using Api.DTO.Users;
using Domain.Data.Models;
using Domain.Interfaces;
using Domain.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Controllers;

[Route("auth")]
public sealed class AuthController(ICurrentUser currentUser, IAuthService auth, IUserService users, JwtService jwt)
    : BaseController(currentUser)
{
    /// <summary>Sign in with e-mail and password.</summary>
    [ProducesResponseType<TokenResponse>(200)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [ProducesResponseType<ProblemDetails>(429)]
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request,
        [FromServices] IValidator<LoginRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Tokens(await auth.AuthenticateAsync(request.Email!, request.Password!, ct));
    }

    /// <summary>Exchange a refresh token for a new pair of tokens.</summary>
    /// <remarks>Each refresh token works once. Save the new one from the response.</remarks>
    [ProducesResponseType<TokenResponse>(200)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshRequest request,
        [FromServices] IValidator<RefreshRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return Tokens(await auth.RefreshAsync(request.RefreshToken!, ct));
    }

    /// <summary>Sign out by ending the session of a refresh token.</summary>
    [ProducesResponseType(204)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(401)]
    [HttpPost("revoke")]
    [Authorize]
    public async Task<IActionResult> Revoke(RevokeRequest request,
        [FromServices] IValidator<RevokeRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await auth.RevokeAsync(request.RefreshToken!, CurrentUser.Id!.Value, ct);
        return NoContent();
    }

    /// <summary>Send a password recovery code by e-mail.</summary>
    /// <remarks>The response is the same whether or not the account exists.</remarks>
    [ProducesResponseType(204)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(429)]
    [HttpPost("password-recovery")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> SendPasswordRecovery(PasswordRecoveryRequest request,
        [FromServices] IValidator<PasswordRecoveryRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await auth.SendRecoveryCodeAsync(request.Email!, ct);
        return NoContent();
    }

    /// <summary>Check a recovery code before asking for the new password.</summary>
    /// <remarks>Wrong codes count towards the same limit as /auth/recover-password. The code stays valid.</remarks>
    [ProducesResponseType(204)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(422)]
    [ProducesResponseType<ProblemDetails>(429)]
    [HttpPost("verify-recovery-code")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> VerifyRecoveryCode(VerifyRecoveryCodeRequest request,
        [FromServices] IValidator<VerifyRecoveryCodeRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await auth.VerifyRecoveryCodeAsync(request.Email!, request.Code!, ct);
        return NoContent();
    }

    /// <summary>Set a new password with the code received by e-mail.</summary>
    /// <remarks>This ends every open session of the account.</remarks>
    [ProducesResponseType(204)]
    [ProducesResponseType<HttpValidationProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(422)]
    [ProducesResponseType<ProblemDetails>(429)]
    [HttpPost("recover-password")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> RecoverPassword(RecoverPasswordRequest request,
        [FromServices] IValidator<RecoverPasswordRequest> validator, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        await auth.RecoverPasswordAsync(request.Email!, request.Code!, request.Password!, ct);
        return NoContent();
    }

    /// <summary>Get the signed-in user and what they can do.</summary>
    [ProducesResponseType<CurrentUserResponse>(200)]
    [ProducesResponseType<ProblemDetails>(401)]
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct) =>
        CurrentUserResponse.From(await users.GetByIdAsync(CurrentUser.Id!.Value, ct));

    private TokenResponse Tokens(AuthSession session)
    {
        var (token, expiresAt) = jwt.Issue(session.User);
        return new(token, expiresAt, session.RefreshToken, session.RefreshTokenExpiresAt.UtcDateTime);
    }
}
