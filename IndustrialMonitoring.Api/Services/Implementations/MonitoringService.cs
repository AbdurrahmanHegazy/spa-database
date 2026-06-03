using System.Text.Json;
using IndustrialMonitoring.Api.Models.Monitoring;
using IndustrialMonitoring.Api.Services.Interfaces;
using Npgsql;
using StackExchange.Redis;

namespace IndustrialMonitoring.Api.Services.Implementations;

public class MonitoringService : IMonitoringService
{
    private const string RedisKeyPrefix = "industrial:latest:";
    private static readonly TimeSpan OfflineThreshold = TimeSpan.FromMinutes(5);

    private readonly IConnectionMultiplexer _redisConnection;
    private readonly IDatabase _redis;
    private readonly string _connectionString;

    public MonitoringService(IConnectionMultiplexer redis, IConfiguration configuration)
    {
        _redisConnection = redis;
        _redis = redis.GetDatabase();
        _connectionString =
            configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing.");
    }

    public MonitoringResponse GetMonitoringData()
    {
        var enabledNodeIds = GetEnabledTagNodeIdsFromDatabase();
        var latestReadings = GetLatestReadingsFromRedis(enabledNodeIds);

        int healthySignalsCount = latestReadings.Count(x =>
            string.Equals(x.Quality, "Good", StringComparison.OrdinalIgnoreCase));

        int warningSignalsCount = latestReadings.Count(x =>
            !string.Equals(x.Quality, "Good", StringComparison.OrdinalIgnoreCase));

        int offlineTagsCount = latestReadings.Count(x =>
            string.Equals(GetStatus(x), "offline", StringComparison.OrdinalIgnoreCase));

        return new MonitoringResponse
        {
            Summary = new List<MonitoringSummaryItemDto>
            {
                new()
                {
                    Title = "Streaming Tags",
                    Value = latestReadings.Count.ToString(),
                    Subtitle = "Enabled live points"
                },
                new()
                {
                    Title = "Healthy Signals",
                    Value = healthySignalsCount.ToString(),
                    Subtitle = "Good quality enabled values"
                },
                new()
                {
                    Title = "Warning Signals",
                    Value = warningSignalsCount.ToString(),
                    Subtitle = "Enabled tags needing attention"
                },
                new()
                {
                    Title = "Offline Tags",
                    Value = offlineTagsCount.ToString(),
                    Subtitle = "Enabled tags with no recent updates"
                }
            },
            LiveTags = latestReadings
                .OrderBy(x => x.TagName)
                .Select(x => new LiveTagDto
                {
                    Id = BuildTagId(x.TagName),
                    Group = ExtractGroupName(x.TagName),
                    Tag = FormatTagDisplayName(x.TagName),
                    Value = x.Value,
                    Quality = x.Quality,
                    Freshness = FormatFreshness(x.Timestamp),
                    Status = GetStatus(x)
                })
                .ToList()
        };
    }

    private HashSet<string> GetEnabledTagNodeIdsFromDatabase()
    {
        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();

        const string sql = """
            SELECT t.node_id
            FROM public.opcua_tags t
            INNER JOIN public.opcua_sections s
                ON s.id = t.section_id
            WHERE t.is_enabled = TRUE;
            """;

        using var command = new NpgsqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            string nodeId = reader.GetString(reader.GetOrdinal("node_id"));
            results.Add(nodeId);
        }

        return results;
    }

    private List<TagRedisReading> GetLatestReadingsFromRedis(HashSet<string> enabledNodeIds)
    {
        var results = new List<TagRedisReading>();

        if (enabledNodeIds.Count == 0)
        {
            return results;
        }

        var endpoints = _redisConnection.GetEndPoints();

        if (endpoints.Length == 0)
        {
            return results;
        }

        var server = _redisConnection.GetServer(endpoints.First());

        foreach (var key in server.Keys(pattern: $"{RedisKeyPrefix}*"))
        {
            RedisValue rawValue = _redis.StringGet(key);

            if (rawValue.IsNullOrEmpty)
            {
                continue;
            }

            string json = rawValue.ToString();

            if (json.StartsWith("\"", StringComparison.Ordinal))
            {
                json = JsonSerializer.Deserialize<string>(json) ?? json;
            }

            var reading = JsonSerializer.Deserialize<TagRedisReading>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (reading is null)
            {
                continue;
            }

            if (!enabledNodeIds.Contains(reading.TagName))
            {
                continue;
            }
            Console.WriteLine(
    $"[MonitoringService] Redis reading matched -> Tag: {reading.TagName}, Value: {reading.Value}, Timestamp: {reading.Timestamp}, Source: {reading.Source}");

            results.Add(reading);
        }
        Console.WriteLine($"[MonitoringService] Total matched Redis readings: {results.Count}");

        return results;
    }

    private static string BuildTagId(string tagName)
    {
        return tagName
            .ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("\"", "")
            .Replace(".", "-")
            .Replace(";", "-")
            .Replace("=", "-");
    }

    private static string ExtractGroupName(string tagName)
    {
        var quotedParts = GetQuotedParts(tagName);

        if (quotedParts.Count >= 1)
        {
            return quotedParts[0];
        }

        var dotParts = tagName.Split('.', StringSplitOptions.RemoveEmptyEntries);

        if (dotParts.Length > 0)
        {
            return dotParts[0];
        }

        return "Unknown Group";
    }

    private static string FormatTagDisplayName(string tagName)
    {
        var quotedParts = GetQuotedParts(tagName);

        if (quotedParts.Count >= 2)
        {
            return $"{quotedParts[1]} - {quotedParts[^1]}";
        }

        if (quotedParts.Count == 1)
        {
            return quotedParts[0];
        }

        return tagName;
    }

    private static List<string> GetQuotedParts(string text)
    {
        var parts = new List<string>();
        int startIndex = -1;

        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '"')
            {
                if (startIndex == -1)
                {
                    startIndex = i + 1;
                }
                else
                {
                    parts.Add(text[startIndex..i]);
                    startIndex = -1;
                }
            }
        }

        return parts;
    }

    private static string FormatFreshness(string timestampText)
    {
        if (!TryParseTimestampUtc(timestampText, out DateTime timestampUtc))
        {
            return "--";
        }

        TimeSpan age = DateTime.UtcNow - timestampUtc;

        if (age.TotalSeconds < 60)
        {
            return $"{Math.Max(1, (int)age.TotalSeconds)}s ago";
        }

        if (age.TotalMinutes < 60)
        {
            return $"{Math.Max(1, (int)age.TotalMinutes)}m ago";
        }

        return $"{Math.Max(1, (int)age.TotalHours)}h ago";
    }

    private static string GetStatus(TagRedisReading reading)
    {
        if (!string.Equals(reading.Quality, "Good", StringComparison.OrdinalIgnoreCase))
        {
            return "warning";
        }

        if (!TryParseTimestampUtc(reading.Timestamp, out DateTime timestampUtc))
        {
            return "offline";
        }

        TimeSpan age = DateTime.UtcNow - timestampUtc;

        return age > OfflineThreshold ? "offline" : "online";
    }

    private static bool TryParseTimestampUtc(string timestampText, out DateTime timestampUtc)
    {
        if (!DateTime.TryParse(timestampText, out DateTime parsedTimestamp))
        {
            timestampUtc = default;
            return false;
        }

        timestampUtc = parsedTimestamp.ToUniversalTime();
        return true;
    }

    private class TagRedisReading
    {
        public string TagName { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public string Quality { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
    }
}