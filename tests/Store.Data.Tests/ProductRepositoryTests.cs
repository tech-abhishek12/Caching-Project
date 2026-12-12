using Store.Data.Models;

namespace Store.Data.Tests;

[Collection("Store")]
public sealed class ProductRepositoryTests(StoreFixture store)
{
    [Fact]
    public async Task Product_can_be_created_read_updated_and_deleted()
    {
        var id = await store.Database.CreateAsync(new ProductInput(1, "Monitor", 199.99m, 5));
        var created = await store.Database.GetByIdAsync(id);
        Assert.NotNull(created);
        Assert.Equal(("Monitor", 199.99m, 5), (created.Name, created.Price, created.Stock));

        Assert.True(await store.Database.UpdateAsync(id, new ProductInput(1, "Monitor 27\"", 249.5m, 3)));
        var updated = await store.Database.GetByIdAsync(id);
        Assert.NotNull(updated);
        Assert.Equal(("Monitor 27\"", 249.5m, 3), (updated.Name, updated.Price, updated.Stock));

        Assert.True(await store.Database.DeleteAsync(id));
        Assert.Null(await store.Database.GetByIdAsync(id));
        Assert.False(await store.Database.DeleteAsync(id));
    }

    [Fact]
    public async Task Sql_injection_attempt_is_stored_as_plain_text()
    {
        const string attack = "x', 1, 1); DROP TABLE dbo.OrderItems; --";

        var id = await store.AddProductAsync(name: attack);

        Assert.Equal(attack, (await store.Database.GetByIdAsync(id))!.Name);
        await store.Orders.PlaceAsync(new OrderInput("Still works", [new OrderItemInput(id, 1)]));
    }

    [Fact]
    public async Task Unknown_category_is_rejected() =>
        await Assert.ThrowsAsync<InvalidReferenceException>(
            () => store.Products.CreateAsync(new ProductInput(int.MaxValue, "Orphan", 1m, 1)));

    [Fact]
    public async Task Catalog_groups_products_under_their_category()
    {
        var id = await store.AddProductAsync(stock: 0);

        var category = Assert.Single(store.Database.GetCatalog(), c => c.Products.Any(p => p.Id == id));

        Assert.Equal(1, category.Id);
        Assert.False(category.Products.Single(p => p.Id == id).InStock);
    }
}
