using Api.Commands;
using Api.Extensions;
using Api.Initializers;

System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");

var isCreateAdmin = args is [CreateAdminCommand.Name, ..];
var builder = WebApplication.CreateBuilder(args);

// ---------- Configuration ----------
builder.ConfigureEnvironment(args);

// ---------- Logging ----------
builder.Logging.ClearProviders();
if (!isCreateAdmin) builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// ---------- Services ----------
builder.Services.ConfigureCustomServices(builder.Configuration);

// ---------- Web host ----------
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

var app = builder.Build();

// ---------- Application ----------
if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
    throw new InvalidOperationException("Configure ConnectionStrings:Default.");

if (isCreateAdmin) return await CreateAdminCommand.RunAsync(app.Services);

app.ConfigureApplication();
await app.RunAsync();
return 0;
