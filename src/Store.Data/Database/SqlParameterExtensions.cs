using System.Data;
using Microsoft.Data.SqlClient;

namespace Store.Data.Database;

/// <summary>
/// Adds parameters with explicit types and sizes. This avoids AddWithValue, which guesses the type
/// and can cause implicit conversions and a separate query plan for every string length.
/// </summary>
internal static class SqlParameterExtensions
{
    public static void AddInt(this SqlParameterCollection parameters, string name, int value) =>
        parameters.Add(name, SqlDbType.Int).Value = value;

    public static void AddNVarChar(this SqlParameterCollection parameters, string name, int size, string value) =>
        parameters.Add(name, SqlDbType.NVarChar, size).Value = value;

    public static void AddMoney(this SqlParameterCollection parameters, string name, byte precision, decimal value) =>
        parameters.Add(new SqlParameter(name, SqlDbType.Decimal)
        {
            Precision = precision,
            Scale = 2,
            Value = decimal.Round(value, 2, MidpointRounding.AwayFromZero)
        });
}
