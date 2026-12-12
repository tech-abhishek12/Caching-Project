using Store.Data.Models;

namespace Store.Data.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Returns every category with its products, read through a disconnected DataSet.</summary>
    IReadOnlyList<CatalogCategory> GetCatalog();

    /// <returns>The ID of the new product.</returns>
    /// <exception cref="InvalidReferenceException">The category does not exist.</exception>
    Task<int> CreateAsync(ProductInput input, CancellationToken cancellationToken = default);

    /// <returns>False if the product does not exist.</returns>
    /// <exception cref="InvalidReferenceException">The category does not exist.</exception>
    Task<bool> UpdateAsync(int id, ProductInput input, CancellationToken cancellationToken = default);

    /// <returns>False if the product does not exist.</returns>
    /// <exception cref="DataConflictException">The product appears in an order.</exception>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
