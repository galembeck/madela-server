using Api.DTO.Auth;
using Api.DTO.Orders;
using Api.DTO.Products;
using Api.DTO.Users;
using Api.Initializers;
using Api.Middleware;
using Api.Validators;
using FluentValidation;
using IoC;
using Microsoft.AspNetCore.Mvc;

namespace Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static void ConfigureCustomServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplication(configuration);
        services.AddLocalAuthentication();
        services.AddHttpPolicies();
        services.AddEmail();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RefreshRequest>, RefreshRequestValidator>();
        services.AddScoped<IValidator<RevokeRequest>, RevokeRequestValidator>();
        services.AddScoped<IValidator<PasswordRecoveryRequest>, PasswordRecoveryRequestValidator>();
        services.AddScoped<IValidator<VerifyRecoveryCodeRequest>, VerifyRecoveryCodeRequestValidator>();
        services.AddScoped<IValidator<RecoverPasswordRequest>, RecoverPasswordRequestValidator>();
        services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
        services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();
        services.AddScoped<IValidator<ProductRequest>, ProductRequestValidator>();
        services.AddScoped<IValidator<OrderRequest>, OrderRequestValidator>();
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = ctx =>
            {
                var errors = ctx.ModelState.Where(x => x.Value?.Errors.Count > 0)
                    .ToDictionary(x => x.Key, x => new[] { "The value is missing or invalid." });
                var problem = new HttpValidationProblemDetails(errors) { Status = 400 };
                ApiProblems.Customize(ctx.HttpContext, problem);
                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            };
        });
        services.AddProblemDetails(options => options.CustomizeProblemDetails = problem =>
            ApiProblems.Customize(problem.HttpContext, problem.ProblemDetails));
        services.AddApiDocumentation();
    }
}
