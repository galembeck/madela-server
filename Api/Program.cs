using Api.Extensions;
using Api.Initializers;

System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuration ----------
builder.ConfigureEnvironment(args);

// ---------- Logging ----------
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// ---------- Services ----------
builder.Services.ConfigureCustomServices(builder.Configuration);

// ---------- Web host ----------
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

var app = builder.Build();

// ---------- Application ----------
if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
    throw new InvalidOperationException("Configure ConnectionStrings:Default.");

app.ConfigureApplication();
await app.RunAsync();
