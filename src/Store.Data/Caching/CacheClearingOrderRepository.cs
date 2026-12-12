using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Data.Caching;

/// <summary>Clears cached product data after an order, because placing one changes stock levels.</summary>
public sealed class CacheClearingOrderRepository(IOrderRepository inner, ProductCache cache) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        inner.GetByIdAsync(id, cancellationToken);

    public Task<int> PlaceAsync(OrderInput input, CancellationToken cancellationToken = default) =>
        cache.ClearAfterAsync(() => inner.PlaceAsync(input, cancellationToken));
}
