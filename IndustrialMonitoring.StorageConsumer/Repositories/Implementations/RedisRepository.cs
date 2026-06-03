using System.Text.Json;
using IndustrialMonitoring.Shared.Models;
using IndustrialMonitoring.StorageConsumer.Storage.Interfaces;
using StackExchange.Redis;

namespace IndustrialMonitoring.StorageConsumer.Storage.Implementations;

public class RedisRepository : IRedisRepository
{
    private readonly IConnectionMultiplexer _redisConnection;
    private readonly IDatabase _redisDatabase;
    private readonly ILogger<RedisRepository> _logger;
    private const string RedisKeyPrefix = "industrial:latest:";

    public RedisRepository(
    IConnectionMultiplexer redisConnection,
    ILogger<RedisRepository> logger)
    {
        _redisConnection = redisConnection;
        _redisDatabase = redisConnection.GetDatabase();
        _logger = logger;
    }

    public async Task SaveLatestAsync(TagReading reading)
    {
        try
        {
            string key = $"{RedisKeyPrefix}{reading.TagName}";
            string value = JsonSerializer.Serialize(reading);

            await _redisDatabase.StringSetAsync(key, value);

            _logger.LogInformation(
                "Saved latest subscription reading to Redis. Key: {Key}, Tag: {TagName}, Timestamp: {Timestamp:O}",
                key,
                reading.TagName,
                reading.Timestamp);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error while saving latest value to Redis for tag {TagName}.",
                reading.TagName);
        }
    }
}