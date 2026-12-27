using Api.Email;
using Api.Options;
using Domain.Services;

namespace Api.Initializers;

internal static class EmailInitializer
{
    internal static void AddEmail(this IServiceCollection services)
    {
        services.AddOptions<EmailOptions>().BindConfiguration("Email").ValidateDataAnnotations()
            .Validate<IHostEnvironment>((options, env) =>
                    env.IsLocal() || (options.UseTls && options.Host.Length > 0 && options.From.Length > 0),
                "Email:Host, Email:From and Email:UseTls are required outside local environments.")
            .ValidateOnStart();
        services.AddSingleton<EmailService>();
        services.AddSingleton<IEmailService>(sp => sp.GetRequiredService<EmailService>());
        services.AddHostedService(sp => sp.GetRequiredService<EmailService>());
    }
}
