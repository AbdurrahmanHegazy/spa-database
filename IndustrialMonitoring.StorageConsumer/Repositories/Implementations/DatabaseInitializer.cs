using IndustrialMonitoring.StorageConsumer.Configurations;
using IndustrialMonitoring.StorageConsumer.Repositories.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace IndustrialMonitoring.StorageConsumer.Repositories.Implementations;

public class DatabaseInitializer : IDatabaseInitializer
{
    private readonly DatabaseSettings _databaseSettings;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IOptions<DatabaseSettings> databaseOptions,
        ILogger<DatabaseInitializer> logger)
    {
        _databaseSettings = databaseOptions.Value;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_databaseSettings.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await EnsureTagReadingsTableExistsAsync(connection, cancellationToken);

        bool isHypertable = await IsHypertableAsync(connection, cancellationToken);

        _logger.LogInformation(
            "Hypertable check result for public.tag_readings: {IsHypertable}",
            isHypertable);

        if (isHypertable)
        {
            _logger.LogInformation("Table public.tag_readings is already a Timescale hypertable.");
            return;
        }

        bool hasRows = await TableHasRowsAsync(connection, cancellationToken);

        _logger.LogInformation(
            "Table public.tag_readings is not a hypertable yet. HasRows: {HasRows}",
            hasRows);

        await ConvertToHypertableAsync(connection, hasRows, cancellationToken);

        _logger.LogInformation("Database initialization completed successfully.");
    }

    private static async Task EnsureTagReadingsTableExistsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS public.tag_readings (
                id SERIAL,
                tag_name TEXT NOT NULL,
                value TEXT NOT NULL,
                timestamp TIMESTAMP NOT NULL,
                quality TEXT NOT NULL,
                source TEXT NOT NULL,
                PRIMARY KEY (id, timestamp)
            );
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<bool> IsHypertableAsync(
    NpgsqlConnection connection,
    CancellationToken cancellationToken)
    {
        const string sql = """
        SELECT EXISTS (
            SELECT 1
            FROM pg_inherits i
            JOIN pg_class parent ON i.inhparent = parent.oid
            JOIN pg_class child ON i.inhrelid = child.oid
            JOIN pg_namespace n ON n.oid = parent.relnamespace
            WHERE n.nspname = 'public'
              AND parent.relname = 'tag_readings'
              AND child.relname LIKE '_hyper_%_chunk'
        );
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        object? result = await command.ExecuteScalarAsync(cancellationToken);

        return result is bool value && value;
    }

    private static async Task<bool> TableHasRowsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM public.tag_readings
                LIMIT 1
            );
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is bool value && value;
    }

    private static async Task ConvertToHypertableAsync(
    NpgsqlConnection connection,
    bool migrateData,
    CancellationToken cancellationToken)
    {
        string sql = migrateData
            ? """
          SELECT create_hypertable(
              'public.tag_readings',
              'timestamp',
              if_not_exists => TRUE,
              migrate_data => TRUE
          );
          """
            : """
          SELECT create_hypertable(
              'public.tag_readings',
              'timestamp',
              if_not_exists => TRUE
          );
          """;

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}