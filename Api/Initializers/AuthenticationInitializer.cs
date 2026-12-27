using Api.Authentication;
using Api.Options;
using Api.Resources;
using Domain.Interfaces;
using Domain.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace Api.Initializers;

internal static class AuthenticationInitializer
{
    internal static void AddLocalAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>().BindConfiguration("Jwt").ValidateDataAnnotations()
            .Validate(o => o.HasValidKey(), "Jwt:Key must contain at least 32 bytes encoded in Base64.")
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<JwtService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtService>((options, jwt) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = jwt.Validation;
                options.Events = new JwtBearerEvents { OnTokenValidated = ActiveUserEvents.ValidateAsync };
            });

        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser()
                .RequireAssertion(IsUnknownAddress).Build());
    }

    /// <summary>An endpoint that does not say who can use it is closed to everyone. Unknown addresses go on to a 404.</summary>
    private static bool IsUnknownAddress(AuthorizationHandlerContext context) =>
        context.Resource is HttpContext http && http.GetEndpoint() is null;
}
