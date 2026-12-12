using Microsoft.Data.SqlClient;
using Store.Data.Models;

namespace Store.Data.Tests;

[Collection("Store")]
public sealed class OrderRepositoryTests(StoreFixture store)
{
    [Fact]
    public async Task Placing_an_order_saves_it_and_reduces_stock()
    {
        var first = await store.AddProductAsync(stock: 10, price: 5m);
        var second = await store.AddProductAsync(stock: 10, price: 2.5m);

        // The first product is listed twice and should be merged into one line.
        var orderId = await store.Orders.PlaceAsync(new OrderInput("Asha",
            [new OrderItemInput(first, 2), new OrderItemInput(second, 4), new OrderItemInput(first, 1)]));

        var order = await store.Orders.GetByIdAsync(orderId);
        Assert.NotNull(order);
        Assert.Equal(25m, order.Total);
        Assert.Equal([(first, 3), (second, 4)], order.Items.Select(i => (i.ProductId, i.Quantity)));
        Assert.Equal(7, await store.StockInDatabaseAsync(first));
        Assert.Equal(6, await store.StockInDatabaseAsync(second));
    }

    [Fact]
    public async Task Failed_order_rolls_back_stock_already_taken()
    {
        var available = await store.AddProductAsync(stock: 10);
        var scarce = await store.AddProductAsync(stock: 1);

        await Assert.ThrowsAsync<DataConflictException>(() => store.Orders.PlaceAsync(
            new OrderInput("Asha", [new OrderItemInput(available, 5), new OrderItemInput(scarce, 2)])));

        Assert.Equal(10, await store.StockInDatabaseAsync(available));
        Assert.Equal(1, await store.StockInDatabaseAsync(scarce));
    }

    [Fact]
    public async Task Database_error_after_taking_stock_rolls_it_back()
    {
        var product = await store.AddProductAsync(stock: 10);

        // Orders requires a customer name, so its INSERT fails after the stock was taken.
        await Assert.ThrowsAsync<SqlException>(() => store.Orders.PlaceAsync(
            new OrderInput(null!, [new OrderItemInput(product, 5)])));

        Assert.Equal(10, await store.StockInDatabaseAsync(product));
    }

    [Fact]
    public async Task Simultaneous_orders_cannot_oversell()
    {
        var product = await store.AddProductAsync(stock: 5);

        var attempts = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            try
            {
                await store.Orders.PlaceAsync(new OrderInput("Asha", [new OrderItemInput(product, 1)]));
                return true;
            }
            catch (DataConflictException)
            {
                return false;
            }
        }));

        Assert.Equal(5, attempts.Count(succeeded => succeeded));
        Assert.Equal(0, await store.StockInDatabaseAsync(product));
    }

    [Fact]
    public async Task Unknown_product_is_rejected() =>
        await Assert.ThrowsAsync<InvalidReferenceException>(() => store.Orders.PlaceAsync(
            new OrderInput("Asha", [new OrderItemInput(int.MaxValue, 1)])));

    [Fact]
    public async Task Ordered_product_cannot_be_deleted()
    {
        var product = await store.AddProductAsync();
        await store.Orders.PlaceAsync(new OrderInput("Asha", [new OrderItemInput(product, 1)]));

        await Assert.ThrowsAsync<DataConflictException>(() => store.Products.DeleteAsync(product));
    }
}
