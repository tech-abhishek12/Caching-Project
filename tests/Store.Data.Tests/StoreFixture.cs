using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Store.Data.Database;
using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Data.Tests;

/// <summary>Runs the real services against a separate LocalDB database, StoreDbTests.</summary>
public sealed class StoreFixture : IAsyncLifetime
{
    public const int CacheSeconds = 2;

    private readonly ServiceProvider _services = new ServiceCollection()
        .AddLogging()
        .AddStoreData(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:StoreDb"] =
                @"Server=(localdb)\MSSQLLocalDB;Database=StoreDbTests;Integrated Security=true;TrustServerCertificate=true",
            ["Cache:ExpirationSeconds"] = CacheSeconds.ToString()
        }).Build())
        .BuildServiceProvider();

    /// <summary>The repositories as the API uses them, with caching.</summary>
    public IProductRepository Products => _services.GetRequiredService<IProductRepository>();

    public IOrderRepository Orders => _services.GetRequiredService<IOrderRepository>();

    /// <summary>The uncached repository: shows what is really stored, and can write without the cache knowing.</summary>
    public ProductRepository Database => _services.GetRequiredService<ProductRepository>();

    public Task InitializeAsync() => _services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

    public async Task DisposeAsync() => await _services.DisposeAsync();

    public Task<int> AddProductAsync(int stock = 10, decimal price = 5m, string name = "Test product") =>
        Products.CreateAsync(new ProductInput(1, name, price, stock));

    public async Task<int> StockInDatabaseAsync(int productId) =>
        (await Database.GetByIdAsync(productId))!.Stock;
}

// One collection, so tests that share the cache do not run in parallel.
[CollectionDefinition("Store")]
public sealed class StoreCollection : ICollectionFixture<StoreFixture>;
