using Domain.Data.Models;
using Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IoC;

internal static class ServiceInitializer
{
    internal static void AddDomainServices(this IServiceCollection services, IConfiguration config)
    {
        var auth = config.GetSection("Auth").Get<AuthSettings>() ?? new AuthSettings();
        if (!auth.IsValid()) throw new InvalidOperationException("The Auth settings are out of range.");
        services.AddSingleton(auth);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();
    }
}
