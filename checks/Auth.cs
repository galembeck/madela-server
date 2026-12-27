#:property PublishAot=false
#:property ManagePackageVersionsCentrally=false
#:project ../Api/Api.csproj
#:package Microsoft.EntityFrameworkCore.Sqlite@11.0.1
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Api.Authentication;
using Api.Controllers;
using Api.DTO.Auth;
using Api.Extensions;
using Domain.Authorization;
using Domain.Entities;
using Domain.Enumerator;
using Domain.Interfaces;
using Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Repository;

void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("OK " + label); }

// Minimal SMTP server, so the real e-mail service is tested without any outside service.
using var smtp = new TcpListener(IPAddress.Loopback, 0);
smtp.Start();
var mails = Channel.CreateUnbounded<string>();
_ = Task.Run(async () =>
{
    while (true)
    {
        using var peer = await smtp.AcceptTcpClientAsync();
        using var reader = new StreamReader(peer.GetStream());
        using var writer = new StreamWriter(peer.GetStream()) { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 test");
        while (await reader.ReadLineAsync() is { } line)
        {
            if (line.StartsWith("DATA"))
            {
                await writer.WriteLineAsync("354 go");
                var body = new List<string>();
                while (await reader.ReadLineAsync() is { } text && text != ".") body.Add(text);
                mails.Writer.TryWrite(string.Join('\n', body));
            }
            await writer.WriteLineAsync(line.StartsWith("QUIT") ? "221 bye" : "250 ok");
            if (line.StartsWith("QUIT")) break;
        }
    }
});

using var conn = new SqliteConnection("Data Source=:memory:");
conn.Open();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(AuthController).Assembly.GetName().Name, ContentRootPath = Path.GetTempPath() });
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    ["Jwt:Audience"] = "test",
    ["Jwt:Issuer"] = "test",
    ["Cors:AllowedOrigins:0"] = "https://frontend.test",
    ["RateLimit:LoginPermitLimit"] = "1000",
    ["RateLimit:GlobalPermitLimit"] = "1000",
    ["Email:Host"] = "127.0.0.1",
    ["Email:Port"] = ((IPEndPoint)smtp.LocalEndpoint).Port.ToString(),
    ["Email:UseTls"] = "false",
    ["Email:From"] = "painel@madela.test"
});
builder.Services.ConfigureCustomServices(builder.Configuration);
builder.Services.AddScoped<AppDbContext>(sp => new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, sp.GetRequiredService<ICurrentUser>()));
await using var app = builder.Build();
app.ConfigureApplication();
app.MapGet("/unmarked", () => "secret");

const string AdminEmail = "admin@madela.test", WorkerEmail = "worker@madela.test";
var password = $"{Guid.NewGuid()}1";
var newPassword = $"{Guid.NewGuid()}2";
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    await scope.ServiceProvider.GetRequiredService<IUserService>().CreateAsync(new("Admin", AdminEmail, UserRole.ADMIN, password));
}
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body = null, string? token = null)
{
    var request = new HttpRequestMessage(method, path) { Content = body == null ? null : JsonContent.Create(body) };
    if (token != null) request.Headers.Authorization = new("Bearer", token);
    return await client.SendAsync(request);
}
Task<HttpResponseMessage> Post(string path, object body, string? token = null) => Send(HttpMethod.Post, path, body, token);
async Task<TokenResponse> Read(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
async Task<TokenResponse> Login(string email, string pass) => await Read(await Post("/auth/login", new { email, password = pass }));
async Task<T> Db<T>(Func<AppDbContext, Task<T>> query)
{
    using var scope = app.Services.CreateScope();
    return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

// Login and token contents
var admin = await Login(AdminEmail, password);
var jwt = new JsonWebToken(admin.AccessToken);
Check(new[] { "sub", "email", "name", "jti" }.All(c => jwt.TryGetPayloadValue<string>(c, out _)) &&
    !jwt.TryGetPayloadValue<string>("role", out _), "JWT claims, without the role");
Check(jwt.ValidTo - DateTime.UtcNow is { TotalMinutes: > 8 and <= 10 }, "access token lasts 10 minutes");
Check(admin.RefreshTokenExpiresAtUtc - DateTime.UtcNow is { TotalDays: > 6.9 and <= 7 }, "refresh token lasts 7 days");
Check(await Db(async db => (await db.RefreshTokens.SingleAsync()).TokenHash != admin.RefreshToken &&
    (await db.Users.SingleAsync()).LastAccessAt != null), "refresh token stored as a hash, last access saved");
var unknown = await Post("/auth/login", new { email = "nobody@madela.test", password });
var wrong = await Post("/auth/login", new { email = AdminEmail, password = "wrong" });
string Message(string json) => JsonDocument.Parse(json).RootElement.GetProperty("title").GetString()!;
Check(unknown.StatusCode == wrong.StatusCode && (int)wrong.StatusCode == 401 &&
    Message(await unknown.Content.ReadAsStringAsync()) == Message(await wrong.Content.ReadAsStringAsync()), "same error for unknown accounts");

// Refresh and sign out
var second = await Read(await Post("/auth/refresh", new { admin.RefreshToken }));
Check(second.RefreshToken != admin.RefreshToken && (int)(await Send(HttpMethod.Get, "/auth/me", token: second.AccessToken)).StatusCode == 200, "refresh");
Check((int)(await Post("/auth/refresh", new { admin.RefreshToken })).StatusCode == 401, "refresh token works once");
Check((int)(await Post("/auth/refresh", new { refreshToken = "invented" })).StatusCode == 401, "unknown refresh token rejected");
Check((int)(await Post("/auth/revoke", new { second.RefreshToken })).StatusCode == 401, "revoke requires sign-in");
Check((int)(await Post("/auth/revoke", new { second.RefreshToken }, second.AccessToken)).StatusCode == 204 &&
    (int)(await Post("/auth/refresh", new { second.RefreshToken })).StatusCode == 401, "revoke ends the session");
admin = await Login(AdminEmail, password);
await Db(db => db.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1))));
Check((int)(await Post("/auth/refresh", new { admin.RefreshToken })).StatusCode == 401, "expired refresh token rejected");

// Users and roles
Check((int)(await Post("/users", new { name = "X", email = "x@madela.test", role = "PRODUCTION", password = "short" }, admin.AccessToken)).StatusCode == 400, "weak password rejected");
Check((int)(await Post("/users", new { name = "X", email = "x@madela.test", role = "Owner", password }, admin.AccessToken)).StatusCode == 400, "unknown role rejected");
var created = await Post("/users", new { name = "Worker", email = " Worker@Madela.test ".Trim(), role = "PRODUCTION", password }, admin.AccessToken);
var createdBody = await created.Content.ReadAsStringAsync();
Check((int)created.StatusCode == 201 && !createdBody.Contains("ash") && createdBody.Contains("\"PRODUCTION\""), "admin creates a user");
Check((int)(await Post("/users", new { name = "Worker", email = WorkerEmail, role = "FINANCE", password }, admin.AccessToken)).StatusCode == 409, "duplicate e-mail rejected");
var workerId = JsonDocument.Parse(createdBody).RootElement.GetProperty("id").GetString();
var worker = await Login(WorkerEmail, password);
Check((int)(await Send(HttpMethod.Get, "/users", token: worker.AccessToken)).StatusCode == 403 &&
    (int)(await Send(HttpMethod.Get, "/users")).StatusCode == 401 &&
    (int)(await Send(HttpMethod.Get, "/users", token: admin.AccessToken)).StatusCode == 200, "only admins manage users");
Check((int)(await Post("/auth/revoke", new { admin.RefreshToken }, worker.AccessToken)).StatusCode == 204 &&
    await Db(db => db.RefreshTokens.CountAsync(x => x.UserId != Guid.Parse(workerId!))) == 1, "cannot revoke another user's session");
Task<HttpResponseMessage> Update(string id, string role, bool isActive) =>
    Send(HttpMethod.Put, $"/users/{id}", new { name = "Worker", role, isActive }, admin.AccessToken);
await Update(workerId!, "ADMIN", true);
Check((int)(await Send(HttpMethod.Get, "/users", token: worker.AccessToken)).StatusCode == 200, "role change applies to open sessions");
await Update(workerId!, "PRODUCTION", false);
Check((int)(await Send(HttpMethod.Get, "/auth/me", token: worker.AccessToken)).StatusCode == 401 &&
    (int)(await Post("/auth/refresh", new { worker.RefreshToken })).StatusCode == 401 &&
    (int)(await Post("/auth/login", new { email = WorkerEmail, password })).StatusCode == 401, "deactivation blocks access at once");
await Update(workerId!, "PRODUCTION", true);
Check((int)(await Update(jwt.Subject, "PRODUCTION", true)).StatusCode == 422, "admin cannot remove own access");

// Permissions
async Task<int> Status(string path, string? token = null) => (int)(await Send(HttpMethod.Get, path, token: token)).StatusCode;
async Task<string[]> PermissionsOf(string token)
{
    var body = await (await Send(HttpMethod.Get, "/auth/me", token: token)).Content.ReadAsStringAsync();
    Check(!body.Contains("role", StringComparison.OrdinalIgnoreCase), "/auth/me does not send the role");
    return [.. JsonDocument.Parse(body).RootElement.GetProperty("permissions").EnumerateArray().Select(x => x.GetString()!)];
}
worker = await Login(WorkerEmail, password);
Check((await PermissionsOf(admin.AccessToken)).SequenceEqual(Enum.GetNames<Permission>()), "ADMIN can do everything");
Check((await PermissionsOf(worker.AccessToken)).SequenceEqual(
    ["ORDERS_VIEW", "PRODUCTION_VIEW", "PRODUCTION_EDIT", "PRODUCTS_VIEW", "PURCHASES_VIEW"]), "PRODUCTION permissions");
await Update(workerId!, "FINANCE", true);
Check((await PermissionsOf(worker.AccessToken)).SequenceEqual(["ORDERS_VIEW", "PRODUCTION_VIEW", "PRODUCTS_VIEW",
    "PURCHASES_VIEW", "PURCHASES_EDIT", "FINANCE_VIEW", "FINANCE_EDIT", "REPORTS_VIEW", "SETTINGS_COSTS", "SETTINGS_EXPENSES"]),
    "FINANCE permissions, with only the cost tabs in settings");
await Update(workerId!, "PRODUCTION", true);
Check(RolePermissions.For(null).Count == 0 && RolePermissions.For((UserRole)99).Count == 0, "unknown role can do nothing");

string Encode(object value) => Base64UrlEncoder.Encode(JsonSerializer.Serialize(value));
var parts = worker.AccessToken.Split('.');
var payload = JsonSerializer.Deserialize<Dictionary<string, object>>(Base64UrlEncoder.Decode(parts[1]))!;
payload["role"] = "ADMIN";
Check(await Status("/users", $"{parts[0]}.{Encode(payload)}.{parts[2]}") == 401, "edited token rejected");
Check(await Status("/users", $"{Encode(new { alg = "none", typ = "JWT" })}.{Encode(payload)}.") == 401, "unsigned token rejected");
payload["sub"] = jwt.Subject;
Check(await Status("/users", $"{parts[0]}.{Encode(payload)}.{parts[2]}") == 401, "token with another user's ID rejected");
var signed = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
{
    Issuer = "test",
    Audience = "test",
    Expires = DateTime.UtcNow.AddMinutes(5),
    Claims = new Dictionary<string, object> { ["sub"] = workerId!, ["role"] = "ADMIN", ["permissions"] = "SETTINGS_USERS" },
    SigningCredentials = new(new SymmetricSecurityKey(Convert.FromBase64String(builder.Configuration["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256)
});
Check(await Status("/auth/me", signed) == 200 && await Status("/users", signed) == 403, "role inside a valid token is ignored");
Check((int)(await Post("/users", new { name = "X", email = "x@madela.test", role = "ADMIN", password }, worker.AccessToken)).StatusCode == 403 &&
    (int)(await Send(HttpMethod.Put, $"/users/{workerId}", new { name = "Worker", role = "ADMIN", isActive = true }, worker.AccessToken)).StatusCode == 403 &&
    await Db(async db => (await db.Users.SingleAsync(x => x.Email == WorkerEmail)).Role) == UserRole.PRODUCTION, "cannot give oneself a role");
Check(await Status("/unmarked") == 401 && await Status("/unmarked", worker.AccessToken) == 403 &&
    await Status("/unmarked", admin.AccessToken) == 403, "endpoint without a rule is closed to everyone");
Check(await Status("/nothing-here", worker.AccessToken) == 404, "unknown address is a 404");
var open = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
    .Where(x => x.Metadata.GetMetadata<ControllerActionDescriptor>() != null && x.Metadata.GetMetadata<IAllowAnonymous>() == null &&
        x.Metadata.GetMetadata<RequirePermissionAttribute>() == null)
    .Select(x => x.RoutePattern.RawText).Order();
Check(open.SequenceEqual(["auth/me", "auth/revoke"]), "every other endpoint asks for a permission");

// Password recovery
async Task<string> RequestCode()
{
    Check((int)(await Post("/auth/password-recovery", new { email = WorkerEmail })).StatusCode == 204, "recovery requested");
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    var mail = await mails.Reader.ReadAsync(timeout.Token);
    Check(mail.Contains(WorkerEmail), "recovery e-mail delivered");
    return Regex.Match(mail, "^[A-Z2-9]{6}\r?$", RegexOptions.Multiline).Value.Trim();
}
Task<HttpResponseMessage> Recover(string code, string pass) =>
    Post("/auth/recover-password", new { email = WorkerEmail, code, password = pass });
Task<HttpResponseMessage> Verify(string code, string email = WorkerEmail) =>
    Post("/auth/verify-recovery-code", new { email, code });
Task<int> MakeCodeOlder(int minutes) => Db(async db =>
{
    var user = await db.Users.SingleAsync(x => x.Email == WorkerEmail);
    var time = user.RecoveryCodeExpiresAt!.Value.AddMinutes(-minutes);
    return await db.Users.Where(x => x.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.RecoveryCodeExpiresAt, time));
});
Check((int)(await Post("/auth/password-recovery", new { email = "nobody@madela.test" })).StatusCode == 204, "recovery does not reveal unknown accounts");
worker = await Login(WorkerEmail, password);
var code = await RequestCode();
Check(await Db(async db => (await db.Users.SingleAsync(x => x.Email == WorkerEmail)).RecoveryCodeHash is { } hash && !hash.Contains(code)), "recovery code stored as a hash");
await Post("/auth/password-recovery", new { email = WorkerEmail });
await Task.Delay(500);
Check(!mails.Reader.TryRead(out _), "one e-mail a minute");
Check((int)(await Verify("123")).StatusCode == 400, "incomplete code rejected");
Check((int)(await Verify(code, "nobody@madela.test")).StatusCode == 422, "code check does not reveal unknown accounts");
for (var i = 0; i < 5; i++)
    Check((int)(await (i % 2 == 0 ? Verify("000000") : Recover("000000", newPassword))).StatusCode == 422, $"wrong code {i + 1}");
Check((int)(await Recover(code, newPassword)).StatusCode == 422 && (int)(await Verify(code)).StatusCode == 422,
    "both endpoints share the limit of 5 wrong attempts");
await MakeCodeOlder(2);
code = await RequestCode();
await MakeCodeOlder(11);
Check((int)(await Recover(code, newPassword)).StatusCode == 422 && (int)(await Verify(code)).StatusCode == 422, "expired code rejected");
code = await RequestCode();
for (var i = 0; i < 4; i++) await Verify("000000");
for (var i = 0; i < 6; i++) Check((int)(await Verify(code.ToLowerInvariant())).StatusCode == 204, $"right code {i + 1} uses no attempt");
Check((int)(await Recover(code.ToLowerInvariant(), newPassword)).StatusCode == 204, "password changed with the code");
Check((int)(await Recover(code, password)).StatusCode == 422 && (int)(await Verify(code)).StatusCode == 422, "code works once");
Check((int)(await Post("/auth/refresh", new { worker.RefreshToken })).StatusCode == 401, "password change ends open sessions");
Check((int)(await Post("/auth/login", new { email = WorkerEmail, password })).StatusCode == 401 &&
    (await Login(WorkerEmail, newPassword)).AccessToken.Length > 0, "only the new password works");
await app.StopAsync();
