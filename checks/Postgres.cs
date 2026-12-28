#:property PublishAot=false
#:project ../Repository/Repository.csproj
using Domain.Entities;
using Domain.Enumerator;
using Domain.Exceptions;
using Domain.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Repository;
using Repository.Transactions;

// This check only accepts a dedicated loopback test database. Never use application settings.
var connection = Environment.GetEnvironmentVariable("TEST_POSTGRES") ?? throw new Exception("Set TEST_POSTGRES.");
var settings = new NpgsqlConnectionStringBuilder(connection);
if (settings.Database != "mdl_backend_ci" || settings.Host is not ("localhost" or "127.0.0.1"))
    throw new InvalidOperationException("Use only the disposable mdl_backend_ci database on localhost.");

var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
await using var db = new AppDbContext(options);
await db.Database.MigrateAsync();
await using var second = new AppDbContext(options);
var firstRepo = new UserRepository(db);
var secondRepo = new UserRepository(second);
var name = Guid.NewGuid().ToString("N");
var user = await firstRepo.InsertAsync(new User { Name = name, Email = name, PasswordHash = "fixture" });
try
{
    var stale = await secondRepo.GetAsync(user.Id) ?? throw new Exception("Failed to read the record.");
    await firstRepo.UpdatePartialAsync(user.Id, u => u.PasswordHash = "updated");
    stale.PasswordHash = "stale";
    try
    {
        await secondRepo.UpdateAsync(stale);
        throw new Exception("The database accepted a stale update.");
    }
    catch (DbUpdateConcurrencyException) { Console.WriteLine("OK xmin"); }

    db.ChangeTracker.Clear();
    if (await firstRepo.ExecuteSoftDeleteAsync(x => x.Id == user.Id) != 1 ||
        await firstRepo.ExistsAsync(x => x.Id == user.Id)) throw new Exception("Soft delete failed.");
    Console.WriteLine("OK PostgreSQL");
}
finally
{
    db.ChangeTracker.Clear();
    await firstRepo.ExecuteDeleteAsync(x => x.Id == user.Id);
}

// Orders share the same stock, so two people shipping at once must never take the same piece.
OrderService Orders(AppDbContext context) =>
    new(new OrderRepository(context), new ProductRepository(context), new UnitOfWork(context));
async Task<bool> Ship(Guid id)
{
    await using var context = new AppDbContext(options);
    try
    {
        await Orders(context).ShipAsync(id);
        return true;
    }
    catch (BusinessException) { return false; }
}

db.ChangeTracker.Clear();
var products = new ProductRepository(db);
var product = await products.InsertAsync(new Product { Name = name, Stock = 1 });
var orderIds = new List<Guid>();
try
{
    foreach (var code in new[] { "A", "B" })
        orderIds.Add((await Orders(db).CreateAsync(new OrderInput(SalesChannel.NUVEMSHOP, $"{name}{code}",
            new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 21), "PAC", "Ana", "Campinas", "SP",
            [new OrderItemInput(product.Id, 1)]))).Order.Id);

    var results = await Task.WhenAll(orderIds.Concat(orderIds).Select(Ship));
    if (results.Count(shipped => shipped) != 1 || (await products.GetAsync(product.Id))!.Stock != 0)
        throw new Exception("The same piece was shipped twice.");
    Console.WriteLine("OK the last piece ships only once");

    try
    {
        await new ProductService(products).UpdateAsync(product.Id, product.Version, new ProductInput(name, null, 9, 0, null, null));
        throw new Exception("An old product version overwrote the stock.");
    }
    catch (DbUpdateConcurrencyException) { Console.WriteLine("OK an old product version is rejected"); }
}
finally
{
    db.ChangeTracker.Clear();
    await new OrderRepository(db).ExecuteDeleteAsync(x => orderIds.Contains(x.Id));
    await products.ExecuteDeleteAsync(x => x.Id == product.Id);
}
