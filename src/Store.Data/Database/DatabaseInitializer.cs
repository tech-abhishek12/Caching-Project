using Microsoft.Data.SqlClient;

namespace Store.Data.Database;

/// <summary>Creates the database, tables and sample data when they are missing.</summary>
public sealed class DatabaseInitializer(SqlConnectionFactory connections)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await CreateDatabaseAsync(cancellationToken);

        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(await ReadSchemaAsync(cancellationToken), connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        var target = new SqlConnectionStringBuilder(connections.ConnectionString);
        var databaseName = target.InitialCatalog;
        target.InitialCatalog = "master";

        // CREATE DATABASE cannot take a parameter for the name, so QUOTENAME escapes it instead.
        const string sql = """
            IF DB_ID(@Name) IS NULL
            BEGIN
                DECLARE @Sql NVARCHAR(300) = N'CREATE DATABASE ' + QUOTENAME(@Name);
                EXEC (@Sql);
            END;
            """;

        await using var connection = new SqlConnection(target.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddNVarChar("@Name", 128, databaseName);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<string> ReadSchemaAsync(CancellationToken cancellationToken)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("schema.sql")
            ?? throw new InvalidOperationException("The embedded schema.sql resource is missing.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
