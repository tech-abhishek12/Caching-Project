using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Store.Data.Caching;
using Store.Data.Models;

namespace Store.Data.Tests;

[Collection("Store")]
public sealed class CachingTests(StoreFixture store)
{
    [Fact]
    public async Task Cached_value_is_served_until_it_expires()
    {
        var id = await store.AddProductAsync(stock: 10);
        await store.Products.GetByIdAsync(id);

        // Changed directly in the database, so the cache does not know.
        await store.Database.UpdateAsync(id, new ProductInput(1, "Changed", 5m, 99));
        Assert.Equal(10, (await store.Products.GetByIdAsync(id))!.Stock);

        await Task.Delay(TimeSpan.FromSeconds(StoreFixture.CacheSeconds + 0.5));
        Assert.Equal(99, (await store.Products.GetByIdAsync(id))!.Stock);
    }

    [Fact]
    public async Task Placing_an_order_clears_cached_products()
    {
        var id = await store.AddProductAsync(stock: 1);
        await store.Products.GetByIdAsync(id);
        store.Products.GetCatalog();

        await store.Orders.PlaceAsync(new OrderInput("Asha", [new OrderItemInput(id, 1)]));

        Assert.Equal(0, (await store.Products.GetByIdAsync(id))!.Stock);
        Assert.False(store.Products.GetCatalog().SelectMany(c => c.Products).Single(p => p.Id == id).InStock);
    }

    [Fact]
    public async Task Value_loaded_during_a_write_is_not_kept()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new ProductCache(memory, Options.Create(new CacheOptions()), NullLogger<ProductCache>.Instance);

        await cache.GetOrLoadAsync<string>("key", async () =>
        {
            await cache.ClearAfterAsync(() => Task.FromResult(true));
            return "stale";
        });

        Assert.Equal("fresh", await cache.GetOrLoadAsync<string>("key", () => Task.FromResult<string?>("fresh")));
    }
}
