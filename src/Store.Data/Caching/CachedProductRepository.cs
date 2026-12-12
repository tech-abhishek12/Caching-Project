using Store.Data.Models;
using Store.Data.Repositories;

namespace Store.Data.Caching;

/// <summary>Adds caching around another product repository, which stays unaware of it.</summary>
public sealed class CachedProductRepository(IProductRepository inner, ProductCache cache) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await cache.GetOrLoadAsync<IReadOnlyList<Product>>(
            "products", async () => await inner.GetAllAsync(cancellationToken)))!;

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        cache.GetOrLoadAsync($"products:{id}", () => inner.GetByIdAsync(id, cancellationToken));

    public IReadOnlyList<CatalogCategory> GetCatalog() =>
        cache.GetOrLoad("catalog", inner.GetCatalog);

    public Task<int> CreateAsync(ProductInput input, CancellationToken cancellationToken = default) =>
        cache.ClearAfterAsync(() => inner.CreateAsync(input, cancellationToken));

    public Task<bool> UpdateAsync(int id, ProductInput input, CancellationToken cancellationToken = default) =>
        cache.ClearAfterAsync(() => inner.UpdateAsync(id, input, cancellationToken));

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        cache.ClearAfterAsync(() => inner.DeleteAsync(id, cancellationToken));
}
