#:property PublishAot=false
#:property ManagePackageVersionsCentrally=false
#:project ../Api/Api.csproj
#:package Microsoft.EntityFrameworkCore.Sqlite@11.0.1
using System.Reflection;
using System.Text.Json;
using Api.Extensions;
using Api.Controllers;
using Api.DTO.Auth;
using Domain.Entities;
using Domain.Enumerator;
using Domain.Services;
using Domain.Interfaces;
using Domain.Repository;
using Domain.SearchParameter;
using Domain.Exceptions;
using Domain.Util;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Repository;

void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("OK " + label); }
var enums = typeof(UserRole).Assembly.GetTypes().Where(x => x is { IsEnum: true, IsNested: false }).ToList();
Check(enums.All(x => x.Namespace == "Domain.Enumerator"), "enums live in Domain/Enumerator");
Check(enums.SelectMany(x => x.GetFields(BindingFlags.Public | BindingFlags.Static)).All(x => x.IsDefined(typeof(EnumDescriptionAttribute))), "every enum value has a description");
Check(UserRole.ADMIN.GetDescription() == "ADMIN" && ((UserRole)99).GetDescription() == "99", "enum description");
Check(JsonSerializer.Serialize(UserRole.ADMIN) == "\"ADMIN\"", "enum sent to the frontend by name");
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
    ["RateLimit:LoginPermitLimit"] = "3",
    ["RateLimit:GlobalPermitLimit"] = "15"
});
builder.Services.ConfigureCustomServices(builder.Configuration);
builder.Services.AddScoped<AppDbContext>(sp => new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, sp.GetRequiredService<ICurrentUser>()));
await using var app = builder.Build();
app.ConfigureApplication();
app.MapGet("/identity", async (ICurrentUser user, IUserRepository users) =>
{
    var u = await users.InsertAsync(new User { Name = "SECOND", Email = "second@madela.test", PasswordHash = "test" });
    return Results.Ok(new { user.Name, user.Id, u.CreatedBy });
}).RequireAuthorization();
app.MapGet("/fail", (Func<IResult>)(() => throw new ConflictException("Conflict."))).RequireAuthorization();
var pass = $"{Guid.NewGuid()}1";
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var scopedDb = sp.GetRequiredService<AppDbContext>(); scopedDb.Database.EnsureCreated();
    var users = sp.GetRequiredService<IUserService>(); var unit = sp.GetRequiredService<IUnitOfWork>();
    var repo = sp.GetRequiredService<IUserRepository>();
    await using (var tx = await unit.BeginTransactionAsync()) { await users.CreateAsync(new("Test", " Test@Madela.test ", UserRole.ADMIN, pass)); await tx.RollbackAsync(); }
    Check(await repo.CountAsync() == 0 && !scopedDb.ChangeTracker.Entries().Any(), "rollback");
    await using (var tx = await unit.BeginTransactionAsync()) { await users.CreateAsync(new("Test", " Test@Madela.test ", UserRole.ADMIN, pass)); }
    Check(await repo.CountAsync() == 0, "automatic rollback");
    await using (var tx = await unit.BeginTransactionAsync()) { await users.CreateAsync(new("Test", " Test@Madela.test ", UserRole.ADMIN, pass)); await tx.CommitAsync(); }
    var service = (IBaseService<User>)users;
    Check((await service.GetPagedAsync(new() { OrderBy = "UpdatedBy" }, select: x => x.Email)).Rows.Single() == "test@madela.test", "commit and service");
    try { await service.GetPagedAsync(new() { OrderBy = "PasswordHash" }); throw new Exception(); } catch (RequestValidationException) { Console.WriteLine("OK sort whitelist"); }
}
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
client.DefaultRequestHeaders.Add("Origin", "https://frontend.test");
var spec = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
var paths = spec.GetProperty("paths");
Check(paths.GetProperty("/auth/login").GetProperty("post").GetProperty("summary").GetString() == "Sign in with e-mail and password.", "English OpenAPI summary");
Check(!paths.GetProperty("/auth/login").GetProperty("post").TryGetProperty("security", out var sec) || sec.GetArrayLength() == 0, "public login in OpenAPI");
Check(paths.GetProperty("/identity").GetProperty("get").GetProperty("security").GetArrayLength() > 0, "protected route in OpenAPI");
var health = await client.GetAsync("/health");
Check(health.IsSuccessStatusCode && health.Headers.Contains("Access-Control-Allow-Origin"), "CORS + health");
Check((int)(await client.GetAsync("/identity")).StatusCode == 401, "fallback");
var bad = await client.PostAsJsonAsync("/auth/login", new { });
var errors = await bad.Content.ReadAsStringAsync();
Check(errors.Contains("Invalid request data.") && errors.Contains("E-mail is required.") && errors.Contains("Password is required."), "English validation errors");

Check((int)bad.StatusCode == 400 && errors.Contains("correlationId") && errors.Contains("Password") && errors.Contains("VALIDATION_ERROR"), "FluentValidation");
var wrong = await client.PostAsJsonAsync("/auth/login", new { email = "TEST@madela.test", password = "bad" });
Check((int)wrong.StatusCode == 401, "invalid login");
Check((await wrong.Content.ReadAsStringAsync()).Contains("Invalid e-mail or password."), "English login error");
var good = await client.PostAsJsonAsync("/auth/login", new { email = "TEST@madela.test", password = pass });
Check(good.IsSuccessStatusCode, "login");
var token = (await good.Content.ReadFromJsonAsync<TokenResponse>())!;
client.DefaultRequestHeaders.Authorization = new("Bearer", token.AccessToken);
var response = await client.GetAsync("/identity");
var info = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
Check(info!["name"] == "Test" && info["id"] == info["createdBy"] && info["id"] != "system", "JWT claims and audit");
Check((int)(await client.GetAsync("/fail")).StatusCode == 409, "problem mapping");
Check((int)(await client.PostAsJsonAsync("/auth/login", new { })).StatusCode == 429, "login limiter");
client.DefaultRequestHeaders.Add("Accept-Encoding", "gzip");
var openApi = await client.GetAsync("/openapi/v1.json");
Check(openApi.IsSuccessStatusCode && openApi.Content.Headers.ContentEncoding.Contains("gzip"), "OpenAPI gzip");
Check((await client.GetAsync("/scalar/")).IsSuccessStatusCode, "Scalar UI");
for (int i = 0; i < 16; i++) health = await client.GetAsync("/health");
Check((int)health.StatusCode == 429, "global limiter");
await app.StopAsync();

using var checks = app.Services.CreateScope();
var ctx = checks.ServiceProvider.GetRequiredService<AppDbContext>();
var repo2 = checks.ServiceProvider.GetRequiredService<IUserRepository>();
var active = await repo2.GetAllAsync();
Check(!JsonSerializer.Serialize(active).Contains("PasswordHash"), "password hashes omitted");
Check(await repo2.ExecuteUpdateAsync(u => u.Name == "SECOND", u => u.Name, "NEW", "bulk") == 1, "direct update");
Check(await repo2.ExistsAsync(u => u.Name == "NEW" && u.UpdatedBy == "bulk"), "bulk audit");
Check(await repo2.ExecuteSoftDeleteAsync(u => u.Name == "NEW", "cleanup") == 1, "direct soft delete");
Check(await repo2.QueryDeleted().AnyAsync(u => u.UpdatedBy == "cleanup") && !await repo2.ExistsAsync(u => u.Name == "NEW"), "soft filter");
Check(await repo2.ExecuteDeleteAsync(u => u.Name == "NEW") == 1, "direct hard delete");
repo2.Add(new User { Name = "PENDING", Email = "pending", PasswordHash = "test" });
try { await repo2.InsertAsync(new User { Name = "OTHER", Email = "other", PasswordHash = "test" }); throw new Exception("pending changes"); }
catch (InvalidOperationException) { Check(await repo2.CountAsync() == 1, "pending changes protected"); }
ctx.ChangeTracker.Clear();
await using var local = new SqliteConnection("Data Source=:memory:");
await local.OpenAsync();
using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(local).Options);
User Make(string name) => new() { Name = name, Email = name, PasswordHash = "a" };

db.Database.EnsureCreated();

var r = new UserRepository(db);
var a = await r.InsertAsync(Make("A"), "first");
var created = a.CreatedAt;
var rows = await r.InsertRangeAsync(new[] { "B", "C", "D" }.Select(Make), "batch");
Check(rows.Count == 3 && rows.All(x => x.CreatedBy == "batch" && x.CreatedAt == x.UpdatedAt), "insert");
db.ChangeTracker.Clear();
var copy = (await r.GetAsync(a.Id))!;
Check(!db.ChangeTracker.Entries().Any() && copy.Id == a.Id && (await r.GetByIdsAsync([a.Id, a.Id])).Count == 1, "detached reads");
var updated = await r.UpdateAsync(new User { Id = a.Id, Name = "AA", Email = "AA", PasswordHash = "b" }, "editor");
Check(updated.CreatedAt == created && updated.CreatedBy == "first" && updated.UpdatedBy == "editor" && updated.Name == "AA", "audit");
await r.UpdatePartialAsync(a.Id, x => x.PasswordHash = "z", "partial");
Check((await r.GetAsync(a.Id))!.PasswordHash == "z", "partial");
var list = await r.GetAllAsync(x => x.Name != "AA");
foreach (var x in list) x.PasswordHash = "changed";
Check((await r.UpdateRangeAsync(list.Append(Make("missing")), "bulk")).Count == 3 && await r.CountAsync(x => x.UpdatedBy == "bulk") == 3, "range");
var p1 = await r.GetPagedAsync(1, 2, select: x => x.Id, orderBy: q => q.OrderByDescending(x => x.CreatedBy));
var p2 = await r.GetPagedAsync(2, 2, select: x => x.Id, orderBy: q => q.OrderByDescending(x => x.CreatedBy));
Check(p1.PageCount == 2 && p2.RowCount == 4 && p1.Rows.Union(p2.Rows).Count() == 4 && (await r.GetPagedAsync(int.MaxValue, 100)).Rows.Count == 0, "pages");
try { await r.GetPagedAsync(0, 1); throw new Exception(); } catch (ArgumentOutOfRangeException) { }
Check(await r.MaxAsync(x => x.Name) == "D" && await r.MinAsync(x => x.Name, x => x.Name != "AA") == "B", "min max");
var deleted = await r.DeleteAsync(a.Id, "deleter");
Check(deleted.DeletedAt == deleted.UpdatedAt && deleted.UpdatedBy == "deleter" && await r.FindAsync(a.Id) == null && !await r.ExistsAsync(x => x.Id == a.Id), "soft delete");
db.ChangeTracker.Clear();
Check(await r.FindByEmailAsync("AA") == null && await r.IsEmailReservedAsync("AA") && await r.QueryDeleted().CountAsync() == 1, "login + reservation");
Check((await r.DeleteRangeAsync(list.Select(x => x.Id))).Count == 3 && await r.CountAsync() == 0, "soft range");
Check((await r.HardDeleteAsync(a.Id)).Id == a.Id && !await r.IsEmailReservedAsync("AA"), "hard delete");
Check((await r.HardDeleteRangeAsync(list.Select(x => x.Id))).Count == 3 && !await r.QueryDeleted().AnyAsync(), "hard range");
r.Add(a = Make("stage")); await r.SaveChangesAsync();
r.Remove((await r.GetAsync(a.Id))!); await r.SaveChangesAsync();
Check(await r.CountAsync() == 0 && (await r.QueryDeleted().SingleAsync()).CreatedBy == "system", "stage");

