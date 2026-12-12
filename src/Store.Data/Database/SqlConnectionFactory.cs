using Microsoft.Data.SqlClient;

namespace Store.Data.Database;

/// <summary>
/// Creates connections from one connection string. Each caller disposes its connection,
/// which returns it to the ADO.NET connection pool.
/// </summary>
public sealed class SqlConnectionFactory(string connectionString)
{
    public string ConnectionString { get; } = connectionString;

    public SqlConnection Create() => new(ConnectionString);

    public async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = Create();
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
