namespace Api.Initializers;

public static class EnvType
{
    public const string Localhost = "Localhost";
    public const string Development = "Development";
    public const string Homolog = "Homolog";
    public const string Production = "Production";

    internal static readonly string[] All = [Localhost, Development, Homolog, Production];
}

public static class EnvironmentInitializer
{
    /// <summary>Localhost and Development expose the API docs and skip HTTPS redirection.</summary>
    public static bool IsLocal(this IHostEnvironment env) =>
        env.IsEnvironment(EnvType.Localhost) || env.IsDevelopment();

    public static void ConfigureEnvironment(this WebApplicationBuilder builder, string[] args)
    {
        var env = builder.Environment;
        if (!EnvType.All.Contains(env.EnvironmentName))
            throw new InvalidOperationException(
                $"Unknown environment '{env.EnvironmentName}'. Use one of: {string.Join(", ", EnvType.All)}.");

        // .NET loads User Secrets only in Development. Environment variables and arguments must still win.
        if (env.IsEnvironment(EnvType.Localhost))
            builder.Configuration.AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables()
                .AddCommandLine(args);
    }
}
