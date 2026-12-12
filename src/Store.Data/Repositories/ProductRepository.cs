using System.Data;
using Microsoft.Data.SqlClient;
using Store.Data.Database;
using Store.Data.Models;

namespace Store.Data.Repositories;

public sealed class ProductRepository(SqlConnectionFactory connections) : IProductRepository
{
    private const int ForeignKeyViolation = 547;

    private const string SelectProducts = """
        SELECT p.Id, p.CategoryId, c.Name AS CategoryName, p.Name, p.Price, p.Stock
        FROM dbo.Products AS p
        JOIN dbo.Categories AS c ON c.Id = p.CategoryId
        """;

    // ----- Connected model: SqlConnection + SqlCommand + SqlDataReader -----

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand($"{SelectProducts} ORDER BY p.Id;", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var products = new List<Product>();
        while (await reader.ReadAsync(cancellationToken))
        {
            products.Add(MapProduct(reader));
        }

        return products;
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand($"{SelectProducts} WHERE p.Id = @Id;", connection);
        command.Parameters.AddInt("@Id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? MapProduct(reader) : null;
    }

    public async Task<int> CreateAsync(ProductInput input, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO dbo.Products (CategoryId, Name, Price, Stock)
            OUTPUT inserted.Id
            VALUES (@CategoryId, @Name, @Price, @Stock);
            """;

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddInputParameters(command, input);

        try
        {
            return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
        }
        catch (SqlException ex) when (ex.Number == ForeignKeyViolation)
        {
            throw UnknownCategory(input, ex);
        }
    }

    public async Task<bool> UpdateAsync(int id, ProductInput input, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE dbo.Products
            SET CategoryId = @CategoryId, Name = @Name, Price = @Price, Stock = @Stock
            WHERE Id = @Id;
            """;

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddInt("@Id", id);
        AddInputParameters(command, input);

        try
        {
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (SqlException ex) when (ex.Number == ForeignKeyViolation)
        {
            throw UnknownCategory(input, ex);
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("DELETE FROM dbo.Products WHERE Id = @Id;", connection);
        command.Parameters.AddInt("@Id", id);

        try
        {
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (SqlException ex) when (ex.Number == ForeignKeyViolation)
        {
            throw new DataConflictException($"Product {id} appears in an order and cannot be deleted.", ex);
        }
    }

    // ----- Disconnected model: SqlDataAdapter + DataSet -----

    /// <remarks>
    /// Fill opens the connection, copies both result sets into memory and closes it again, so no
    /// connection is held while the data is shaped. It is synchronous because SqlDataAdapter has no
    /// asynchronous Fill.
    /// </remarks>
    public IReadOnlyList<CatalogCategory> GetCatalog()
    {
        const string sql = """
            SELECT Id, Name FROM dbo.Categories ORDER BY Name;
            SELECT Id, CategoryId, Name, Price, Stock FROM dbo.Products ORDER BY Name;
            """;

        using var dataSet = new DataSet();
        using (var connection = connections.Create())
        using (var adapter = new SqlDataAdapter(sql, connection))
        {
            // Unnamed result sets arrive as "Table", "Table1", and so on.
            adapter.TableMappings.Add("Table", "Categories");
            adapter.TableMappings.Add("Table1", "Products");
            adapter.Fill(dataSet);
        }

        var categories = dataSet.Tables["Categories"]!;
        var products = dataSet.Tables["Products"]!;

        // No constraint is enforced: a category added between the two SELECTs must not break the read.
        var categoryProducts = dataSet.Relations.Add(
            "CategoryProducts", categories.Columns["Id"]!, products.Columns["CategoryId"]!, createConstraints: false);

        return categories.AsEnumerable()
            .Select(category => new CatalogCategory(
                category.Field<int>("Id"),
                category.Field<string>("Name")!,
                category.GetChildRows(categoryProducts).Select(MapCatalogProduct).ToList()))
            .ToList();
    }

    private static void AddInputParameters(SqlCommand command, ProductInput input)
    {
        command.Parameters.AddInt("@CategoryId", input.CategoryId);
        command.Parameters.AddNVarChar("@Name", 200, input.Name);
        command.Parameters.AddMoney("@Price", 10, input.Price);
        command.Parameters.AddInt("@Stock", input.Stock);
    }

    private static Product MapProduct(SqlDataReader reader) => new(
        reader.GetInt32(reader.GetOrdinal("Id")),
        reader.GetInt32(reader.GetOrdinal("CategoryId")),
        reader.GetString(reader.GetOrdinal("CategoryName")),
        reader.GetString(reader.GetOrdinal("Name")),
        reader.GetDecimal(reader.GetOrdinal("Price")),
        reader.GetInt32(reader.GetOrdinal("Stock")));

    private static CatalogProduct MapCatalogProduct(DataRow row) => new(
        row.Field<int>("Id"),
        row.Field<string>("Name")!,
        row.Field<decimal>("Price"),
        row.Field<int>("Stock") > 0);

    private static InvalidReferenceException UnknownCategory(ProductInput input, SqlException inner) =>
        new($"Category {input.CategoryId} does not exist.", inner);
}
