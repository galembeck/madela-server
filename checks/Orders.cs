#:property PublishAot=false
#:property ManagePackageVersionsCentrally=false
#:project ../Api/Api.csproj
#:package Microsoft.EntityFrameworkCore.Sqlite@11.0.1
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Api.Controllers;
using Api.DTO.Auth;
using Api.Extensions;
using Domain.Enumerator;
using Domain.Interfaces;
using Domain.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Repository;

void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("OK " + label); }

using var conn = new SqliteConnection("Data Source=:memory:");
conn.Open();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(OrdersController).Assembly.GetName().Name, ContentRootPath = Path.GetTempPath() });
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
    ["Jwt:Audience"] = "test",
    ["Jwt:Issuer"] = "test",
    ["Cors:AllowedOrigins:0"] = "https://frontend.test",
    ["RateLimit:GlobalPermitLimit"] = "1000",
    ["Email:Host"] = "127.0.0.1",
    ["Email:UseTls"] = "false",
    ["Email:From"] = "painel@madela.test"
});
builder.Services.ConfigureCustomServices(builder.Configuration);
builder.Services.AddScoped<AppDbContext>(sp => new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, sp.GetRequiredService<ICurrentUser>()));
await using var app = builder.Build();
app.ConfigureApplication();

var password = $"{Guid.NewGuid()}1";
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    var users = scope.ServiceProvider.GetRequiredService<IUserService>();
    await users.CreateAsync(new("Admin", "admin@madela.test", UserRole.ADMIN, password));
    await users.CreateAsync(new("Worker", "worker@madela.test", UserRole.PRODUCTION, password));
}
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

async Task<string> Login(string email) => (await (await client.PostAsJsonAsync("/auth/login", new { email, password }))
    .Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
var admin = await Login("admin@madela.test");
var worker = await Login("worker@madela.test");

async Task<(int Status, JsonElement Body)> Send(HttpMethod method, string path, object? body = null, string? token = null)
{
    var request = new HttpRequestMessage(method, path) { Content = body == null ? null : JsonContent.Create(body) };
    request.Headers.Authorization = new("Bearer", token ?? admin);
    var response = await client.SendAsync(request);
    var text = await response.Content.ReadAsStringAsync();
    return ((int)response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement);
}
Task<(int Status, JsonElement Body)> Get(string path, string? token = null) => Send(HttpMethod.Get, path, token: token);
Task<(int Status, JsonElement Body)> Post(string path, object? body = null, string? token = null) => Send(HttpMethod.Post, path, body, token);
Guid Id((int Status, JsonElement Body) result) => result.Status == 201 ? result.Body.GetProperty("id").GetGuid() : throw new Exception($"{result.Status} {result.Body}");
string? Situation(JsonElement order) => order.GetProperty("situation").GetString();
async Task<int> Stock(Guid id) => (await Get($"/products/{id}")).Body.GetProperty("stock").GetInt32();
object Product(string name, int stock, int minimum, string? species = "TEAK", decimal? area = 0.3m) =>
    new { name, stock, minimumStock = minimum, woodSpecies = species, woodArea = area };
object Order(string code, string shipBy, params (Guid Id, int Quantity)[] items) => new
{
    channel = "NUVEMSHOP", code, orderedOn = "2026-12-20", shipBy, shippingService = "Correios PAC",
    recipient = "Ana Souza", city = "Campinas", state = "sp",
    items = items.Select(x => new { productId = x.Id, quantity = x.Quantity }).ToArray()
};

// Products
var bowl = Id(await Post("/products", Product("Ozzy Duplo M", 5, 2)));
var bed = Id(await Post("/products", Product("Cama Zizi", 1, 0, null, null)));
Check((await Get("/products", worker)).Body.EnumerateArray().Select(x => x.GetProperty("name").GetString())
    .SequenceEqual(["Cama Zizi", "Ozzy Duplo M"]), "products by name");
Check((await Post("/products", Product("ozzy duplo m", 1, 1))).Status == 422, "product name is unique");
Check((await Post("/products", Product("X", -1, 1))).Status == 400 &&
    (await Post("/products", Product("X", 1, 1, "TEAK", null))).Status == 400 &&
    (await Post("/products", Product("X", 1, 1, null, 1))).Status == 400, "invalid products rejected");
Check((await Post("/products", Product("X", 1, 1), worker)).Status == 403, "PRODUCTION cannot create products");

// Creating
var urgent = await Post("/orders", Order("ns 1", "2026-12-22", (bowl, 3), (bed, 1)));
Check(urgent.Status == 201 && urgent.Body.GetProperty("code").GetString() == "NS 1" &&
    urgent.Body.GetProperty("state").GetString() == "SP" && urgent.Body.GetProperty("items").GetArrayLength() == 2 &&
    Situation(urgent.Body) == "READY", "order with two products");
Check((await Post("/orders", Order("NS 1", "2026-12-22", (bowl, 1)))).Status == 409, "code is unique in the channel");
Check((await Post("/orders", Order("NS 9", "2026-12-22", (Guid.NewGuid(), 1)))).Status == 422, "unknown product rejected");
Check((await Post("/orders", Order("NS 9", "2026-12-19", (bowl, 1)))).Status == 400 &&
    (await Post("/orders", Order("NS 9", "2026-12-22"))).Status == 400 &&
    (await Post("/orders", Order("NS 9", "2026-12-22", (bowl, 0)))).Status == 400 &&
    (await Post("/orders", Order("NS 9", "2026-12-22", (bowl, 1), (bowl, 1)))).Status == 400 &&
    (await Post("/orders", new { })).Status == 400, "invalid orders rejected");
Check((await Post("/orders", Order("NS 9", "2026-12-22", (bowl, 1)), worker)).Status == 403 &&
    (await Get("/orders", worker)).Status == 200, "PRODUCTION sees orders but cannot create them");

// Sharing the stock: 5 bowls. NS 1 takes 3, NS 2 needs 4 and waits, NS 3 still fits in the other 2.
var late = Id(await Post("/orders", Order("NS 3", "2026-12-24", (bowl, 2))));
var large = Id(await Post("/orders", Order("NS 2", "2026-12-23", (bowl, 4))));
var list = (await Get("/orders")).Body.EnumerateArray().ToArray();
Check(list.Select(x => x.GetProperty("code").GetString()).SequenceEqual(["NS 1", "NS 2", "NS 3"]), "most urgent first");
Check(list.Select(Situation).SequenceEqual(["READY", "MISSING_BATCH", "READY"]), "stock shared by urgency");
var demand = (await Get("/orders/demands")).Body.EnumerateArray().Single();
Check(demand.GetProperty("sold").GetInt32() == 9 && demand.GetProperty("missing").GetInt32() == 6 &&
    demand.GetProperty("woodArea").GetDecimal() == 1.8m, "to produce: sold + minimum - stock, with the wood");

// Changing
var changed = await Send(HttpMethod.Put, $"/orders/{large}", Order("NS 2", "2026-12-21", (bed, 1), (bowl, 1)));
Check(changed.Status == 200 && changed.Body.GetProperty("items").GetArrayLength() == 2 &&
    changed.Body.GetProperty("shipBy").GetString() == "2026-12-21" && Situation(changed.Body) == "READY" &&
    Situation((await Get($"/orders/{Id(urgent)}")).Body) == "MISSING_BATCH", "changing an order shares the stock again");
Check((await Send(HttpMethod.Put, $"/orders/{large}", Order("NS 3", "2026-12-21", (bowl, 1)))).Status == 409, "code stays unique when changing");
Check((await Send(HttpMethod.Put, $"/orders/{Guid.NewGuid()}", Order("NS 8", "2026-12-21", (bowl, 1)))).Status == 404, "changing an unknown order");

// Shipping and canceling
var shipped = await Post($"/orders/{large}/ship");
Check(shipped.Status == 200 && shipped.Body.GetProperty("status").GetString() == "SHIPPED" && Situation(shipped.Body) == null &&
    shipped.Body.GetProperty("closedAt").ValueKind == JsonValueKind.String &&
    await Stock(bowl) == 4 && await Stock(bed) == 0, "shipping reduces the stock");
Check((await Post($"/orders/{large}/ship")).Status == 422 && await Stock(bowl) == 4, "an order ships only once");
Check((await Post($"/orders/{Id(urgent)}/ship")).Status == 422 && await Stock(bowl) == 4 &&
    (await Get($"/orders/{Id(urgent)}")).Body.GetProperty("status").GetString() == "OPEN", "without enough stock nothing changes");
Check((await Send(HttpMethod.Put, $"/orders/{large}", Order("NS 2", "2026-12-21", (bowl, 1)))).Status == 422, "a shipped order cannot change");
Check((await Post($"/orders/{Id(urgent)}/cancel")).Body.GetProperty("status").GetString() == "CANCELED" &&
    await Stock(bowl) == 4 && (await Post($"/orders/{Id(urgent)}/ship")).Status == 422, "canceling keeps the stock");
Check((await Get("/orders")).Body.EnumerateArray().Single().GetProperty("id").GetGuid() == late, "closed orders leave the list");
Check((await Post($"/orders/{late}/ship", token: worker)).Status == 403 &&
    (await Post($"/orders/{late}/cancel", token: worker)).Status == 403, "PRODUCTION cannot ship or cancel");
Check((await Get($"/orders/{Guid.NewGuid()}")).Status == 404, "unknown order");
await app.StopAsync();
