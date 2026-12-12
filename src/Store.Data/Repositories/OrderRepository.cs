using System.Data;
using Microsoft.Data.SqlClient;
using Store.Data.Database;
using Store.Data.Models;

namespace Store.Data.Repositories;

public sealed class OrderRepository(SqlConnectionFactory connections) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Two result sets in one round trip: the order, then its items.
        const string sql = """
            SELECT CustomerName, Total, CreatedAt
            FROM dbo.Orders
            WHERE Id = @Id;

            SELECT i.ProductId, p.Name, i.Quantity, i.UnitPrice
            FROM dbo.OrderItems AS i
            JOIN dbo.Products AS p ON p.Id = i.ProductId
            WHERE i.OrderId = @Id
            ORDER BY i.ProductId;
            """;

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddInt("@Id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var customerName = reader.GetString(0);
        var total = reader.GetDecimal(1);
        var createdAt = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);

        await reader.NextResultAsync(cancellationToken);
        var items = new List<OrderItem>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new OrderItem(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetDecimal(3)));
        }

        return new Order(id, customerName, total, createdAt, items);
    }

    public async Task<int> PlaceAsync(OrderInput input, CancellationToken cancellationToken = default)
    {
        // Merge repeated products, and always lock rows in the same order so that two
        // orders for the same products cannot deadlock each other.
        var lines = input.Items
            .GroupBy(item => item.ProductId)
            .Select(group => (ProductId: group.Key, Quantity: group.Sum(item => item.Quantity)))
            .OrderBy(line => line.ProductId)
            .ToList();

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        try
        {
            var items = new List<(int ProductId, int Quantity, decimal UnitPrice)>();
            foreach (var (productId, quantity) in lines)
            {
                var unitPrice = await TakeStockAsync(transaction, productId, quantity, cancellationToken);
                items.Add((productId, quantity, unitPrice));
            }

            var total = items.Sum(item => item.Quantity * item.UnitPrice);
            var orderId = await InsertOrderAsync(transaction, input.CustomerName, total, cancellationToken);

            foreach (var (productId, quantity, unitPrice) in items)
            {
                await InsertItemAsync(transaction, orderId, productId, quantity, unitPrice, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return orderId;
        }
        catch
        {
            await RollbackAsync(transaction);
            throw;
        }
    }

    /// <summary>
    /// Checks and reduces the stock in a single UPDATE, so two simultaneous orders cannot both
    /// take the last unit. Returns the current price.
    /// </summary>
    private static async Task<decimal> TakeStockAsync(
        SqlTransaction transaction, int productId, int quantity, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.Products
            SET Stock = Stock - @Quantity
            OUTPUT inserted.Price
            WHERE Id = @ProductId AND Stock >= @Quantity;
            """;

        await using var command = new SqlCommand(sql, transaction.Connection, transaction);
        command.Parameters.AddInt("@ProductId", productId);
        command.Parameters.AddInt("@Quantity", quantity);

        if (await command.ExecuteScalarAsync(cancellationToken) is decimal price)
        {
            return price;
        }

        // No row was updated: find out which of the two reasons applies.
        if (await ProductExistsAsync(transaction, productId, cancellationToken))
        {
            throw new DataConflictException($"Product {productId} does not have {quantity} in stock.");
        }

        throw new InvalidReferenceException($"Product {productId} does not exist.");
    }

    private static async Task<bool> ProductExistsAsync(
        SqlTransaction transaction, int productId, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(
            "SELECT 1 FROM dbo.Products WHERE Id = @ProductId;", transaction.Connection, transaction);
        command.Parameters.AddInt("@ProductId", productId);
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    private static async Task<int> InsertOrderAsync(
        SqlTransaction transaction, string customerName, decimal total, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.Orders (CustomerName, Total)
            OUTPUT inserted.Id
            VALUES (@CustomerName, @Total);
            """;

        await using var command = new SqlCommand(sql, transaction.Connection, transaction);
        command.Parameters.AddNVarChar("@CustomerName", 200, customerName);
        command.Parameters.AddMoney("@Total", 18, total);
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task InsertItemAsync(
        SqlTransaction transaction, int orderId, int productId, int quantity, decimal unitPrice,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
            VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice);
            """;

        await using var command = new SqlCommand(sql, transaction.Connection, transaction);
        command.Parameters.AddInt("@OrderId", orderId);
        command.Parameters.AddInt("@ProductId", productId);
        command.Parameters.AddInt("@Quantity", quantity);
        command.Parameters.AddMoney("@UnitPrice", 10, unitPrice);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task RollbackAsync(SqlTransaction transaction)
    {
        try
        {
            // Not cancellable: the rollback must run even when the request was cancelled.
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            // The server has already ended the transaction (for example, the connection dropped),
            // so there is nothing left to undo. The caller rethrows the original error.
        }
    }
}
