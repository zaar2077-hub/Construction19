global using Xunit;
global using Construction.Domain;
global using Construction.Application;
using Construction.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Construction.Tests;

public abstract class DatabaseTest : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
    protected readonly IStore Store;
    protected readonly CatalogService Catalog;
    protected readonly Warehouse Warehouse;
    protected readonly PeopleService People;
    protected readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);
    protected readonly Material Brick;
    protected readonly Supplier Supplier;
    protected readonly Request Order;

    protected DatabaseTest()
    {
        Store = new SqliteStore(path);
        Example.Load(Store);
        Catalog = new CatalogService(Store);
        Warehouse = new Warehouse(Store, new FifoAllocator());
        People = new PeopleService(Store, TimeProvider.System);
        Brick = All<Material>().Single(m => m.Name == "Кирпич");
        Supplier = All<Supplier>().First();
        Order = Assert.Single(All<Request>());
    }

    protected IReadOnlyList<T> All<T>() where T : Entity => Store.Read(db => db.All<T>());

    public void Dispose()
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true };
        using var db = new SqliteConnection(connection.ToString());
        SqliteConnection.ClearPool(db);
        File.Delete(path);
        GC.SuppressFinalize(this);
    }
}
