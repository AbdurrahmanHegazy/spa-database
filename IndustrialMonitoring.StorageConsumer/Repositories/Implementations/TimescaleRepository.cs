using IndustrialMonitoring.Shared.Models;
using IndustrialMonitoring.StorageConsumer.Configurations;
using IndustrialMonitoring.StorageConsumer.Storage.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace IndustrialMonitoring.StorageConsumer.Storage.Implementations;

public class TimescaleRepository : IReadingRepository
{
    private readonly DatabaseSettings _databaseSettings;
    private readonly ILogger<TimescaleRepository> _logger;

    public TimescaleRepository(
        IOptions<DatabaseSettings> databaseOptions,
        ILogger<TimescaleRepository> logger)
    {
        _databaseSettings = databaseOptions.Value;
        _logger = logger;
    }

    public async Task SaveAsync(TagReading reading, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_databaseSettings.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        const string insertSql = """
            INSERT INTO public.tag_readings (tag_name, value, timestamp, quality, source)
            VALUES (@tagName, @value, @timestamp, @quality, @source);
            """;

        await using var insertCommand = new NpgsqlCommand(insertSql, connection);
        insertCommand.Parameters.AddWithValue("tagName", reading.TagName);
        insertCommand.Parameters.AddWithValue("value", reading.Value);
        insertCommand.Parameters.AddWithValue("timestamp", reading.Timestamp);
        insertCommand.Parameters.AddWithValue("quality", reading.Quality);
        insertCommand.Parameters.AddWithValue("source", reading.Source);

        int rows = await insertCommand.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogInformation(
            "Timescale SaveAsync completed -> Tag: {TagName}, Rows: {Rows}",
            reading.TagName,
            rows);
    }
}