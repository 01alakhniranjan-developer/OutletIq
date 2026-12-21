using System.Data.Common;
using Microsoft.Extensions.Options;
using Npgsql;
using OutletIQ.Application.Features.Ai;

namespace OutletIQ.Infrastructure.Ai;

/// <summary>
/// Runs AI-generated SQL with as little power as possible:
/// - READ ONLY transaction (PostgreSQL rejects any write),
/// - statement_timeout (no runaway queries),
/// - SET LOCAL ROLE to a role that can only SELECT from the ai_* views,
/// - app.allowed_outlets session setting that the views use to filter rows to the user's outlets,
/// - an outer LIMIT, and the transaction is always rolled back.
/// SET LOCAL / set_config(..., true) only last until the transaction ends, so a pooled
/// connection goes back to the pool clean.
/// </summary>
internal sealed class AiQueryExecutor(NpgsqlDataSource dataSource, IOptions<AiOptions> options) : IAiQueryExecutor
{
    public async Task<AiQueryResult> ExecuteAsync(string sql, IReadOnlyList<Guid> outletIds, CancellationToken ct)
    {
        var opts = options.Value;
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);

        await ExecuteAsync(connection, tx, "SET TRANSACTION READ ONLY", ct);
        await ExecuteAsync(connection, tx, $"SET LOCAL statement_timeout = {opts.StatementTimeoutMs}", ct);

        await using (var scope = new NpgsqlCommand("SELECT set_config('app.allowed_outlets', @ids, true)", connection, tx))
        {
            scope.Parameters.AddWithValue("ids", string.Join(',', outletIds));
            await scope.ExecuteScalarAsync(ct);
        }

        // Role name comes from our own configuration, not from user input; quote it as an identifier anyway.
        await ExecuteAsync(connection, tx, $"SET LOCAL ROLE \"{opts.ReaderRole.Replace("\"", "")}\"", ct);

        // The outer query caps the rows no matter what the inner query asks for.
        await using var command = new NpgsqlCommand($"SELECT * FROM ({sql}) AS ai_result LIMIT {opts.MaxRows}", connection, tx);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
        var rows = new List<object?[]>();
        while (await reader.ReadAsync(ct))
        {
            var row = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
                row[i] = ToJsonFriendly(reader, i);
            rows.Add(row);
        }

        await reader.CloseAsync();
        await tx.RollbackAsync(ct);
        return new AiQueryResult(columns, rows);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, NpgsqlTransaction tx, string sql, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection, tx);
        await command.ExecuteNonQueryAsync(ct);
    }

    /// <summary>Converts database values to types that serialize cleanly to JSON for the UI and the model.</summary>
    private static object? ToJsonFriendly(DbDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return null;
        return reader.GetDataTypeName(ordinal) switch
        {
            "date" => reader.GetFieldValue<DateOnly>(ordinal).ToString("yyyy-MM-dd"),
            "uuid" => reader.GetGuid(ordinal).ToString(),
            _ => reader.GetValue(ordinal) switch
            {
                DateTime dt => dt.ToString("O"),
                DateTimeOffset dto => dto.ToString("O"),
                decimal d => decimal.Round(d, 2, MidpointRounding.AwayFromZero),
                var v and (string or bool or int or long or short or double or float) => v,
                var v => v.ToString()
            }
        };
    }
}
