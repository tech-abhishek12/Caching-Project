using Store.Data.Models;

namespace Store.Data.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Takes the stock and saves the order in one transaction: either all of it happens or none.</summary>
    /// <returns>The ID of the new order.</returns>
    /// <exception cref="InvalidReferenceException">A product does not exist.</exception>
    /// <exception cref="DataConflictException">A product has too little stock.</exception>
    Task<int> PlaceAsync(OrderInput input, CancellationToken cancellationToken = default);
}
