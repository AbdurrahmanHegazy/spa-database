using System.Globalization;
using IndustrialMonitoring.Api.Helpers;
using IndustrialMonitoring.Api.Models.Energy;
using IndustrialMonitoring.Api.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace IndustrialMonitoring.Api.Services.Implementations;

public class EnergyCalculationService : IEnergyCalculationService
{
    private readonly string _connectionString;

    public EnergyCalculationService(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing.");
    }

    public EnergyCalculationResponse CalculateEnergyFromPower(
        string? tagId,
        string? from,
        string? to,
        string? timeRange)
    {
        var selectedTag = ResolveSelectedTag(tagId);
        var (resolvedFrom, resolvedTo, resolvedTimeRange) = ResolveTimeWindow(from, to, timeRange);

        if (string.IsNullOrWhiteSpace(selectedTag))
        {
            return BuildEmptyResponse(resolvedFrom, resolvedTo, resolvedTimeRange);
        }

        var rows = LoadNumericRows(selectedTag, resolvedFrom, resolvedTo);

        if (rows.Count < 2)
        {
            return new EnergyCalculationResponse
            {
                SelectedTag = selectedTag,
                TimeRange = resolvedTimeRange,
                From = TimeZoneHelper.UtcToRome(resolvedFrom).ToString("yyyy-MM-dd HH:mm"),
                To = TimeZoneHelper.UtcToRome(resolvedTo).ToString("yyyy-MM-dd HH:mm"),
                SamplesCount = rows.Count,
                FirstSampleTime = rows.Count > 0
                    ? TimeZoneHelper.UtcToRome(rows.First().Timestamp).ToString("yyyy-MM-dd HH:mm:ss")
                    : null,
                FirstSampleValue = rows.Count > 0 ? rows.First().Value : null,
                LastSampleTime = rows.Count > 0
                    ? TimeZoneHelper.UtcToRome(rows.Last().Timestamp).ToString("yyyy-MM-dd HH:mm:ss")
                    : null,
                LastSampleValue = rows.Count > 0 ? rows.Last().Value : null,
                TotalEnergy = 0,
                PowerUnit = "W",
                EnergyUnit = "kWh",
                Warning = "Not enough numeric samples to calculate energy."
            };
        }

        double totalEnergy = 0;

        for (int i = 0; i < rows.Count - 1; i++)
        {
            var current = rows[i];
            var next = rows[i + 1];

            var deltaHours = (next.Timestamp - current.Timestamp).TotalHours;

            if (deltaHours <= 0)
            {
                continue;
            }

            var averagePowerWatts = (current.Value + next.Value) / 2.0;
            var averagePowerKilowatts = averagePowerWatts / 1000.0;

            totalEnergy += averagePowerKilowatts * deltaHours;
        }

        return new EnergyCalculationResponse
        {
            SelectedTag = selectedTag,
            TimeRange = resolvedTimeRange,
            From = TimeZoneHelper.UtcToRome(resolvedFrom).ToString("yyyy-MM-dd HH:mm"),
            To = TimeZoneHelper.UtcToRome(resolvedTo).ToString("yyyy-MM-dd HH:mm"),
            SamplesCount = rows.Count,
            FirstSampleTime = TimeZoneHelper.UtcToRome(rows.First().Timestamp).ToString("yyyy-MM-dd HH:mm:ss"),
            FirstSampleValue = rows.First().Value,
            LastSampleTime = TimeZoneHelper.UtcToRome(rows.Last().Timestamp).ToString("yyyy-MM-dd HH:mm:ss"),
            LastSampleValue = rows.Last().Value,
            TotalEnergy = Math.Round(totalEnergy, 3),
            PowerUnit = "W",
            EnergyUnit = "kWh",
            Warning = null
        };
    }

    private static EnergyCalculationResponse BuildEmptyResponse(
        DateTime fromUtc,
        DateTime toUtc,
        string resolvedTimeRange)
    {
        return new EnergyCalculationResponse
        {
            SelectedTag = string.Empty,
            TimeRange = resolvedTimeRange,
            From = TimeZoneHelper.UtcToRome(fromUtc).ToString("yyyy-MM-dd HH:mm"),
            To = TimeZoneHelper.UtcToRome(toUtc).ToString("yyyy-MM-dd HH:mm"),
            SamplesCount = 0,
            TotalEnergy = 0,
            PowerUnit = "W",
            EnergyUnit = "kWh",
            Warning = "No tag selected."
        };
    }

    private List<EnergySampleRow> LoadNumericRows(string tagName, DateTime fromUtc, DateTime toUtc)
    {
        var results = new List<EnergySampleRow>();

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();

        const string sql = """
            SELECT value, "timestamp"
            FROM public.tag_readings
            WHERE tag_name = @tagName
              AND source = 'OPC UA Polling'
              AND "timestamp" >= @fromUtc
              AND "timestamp" <= @toUtc
            ORDER BY "timestamp" ASC
            """;

        using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("tagName", tagName);
        command.Parameters.AddWithValue("fromUtc", fromUtc);
        command.Parameters.AddWithValue("toUtc", toUtc);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var rawValue = reader["value"]?.ToString() ?? string.Empty;

            if (!double.TryParse(rawValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedValue))
            {
                continue;
            }

            results.Add(new EnergySampleRow
            {
                Value = parsedValue,
                Timestamp = DateTime.SpecifyKind(
                    reader.GetDateTime(reader.GetOrdinal("timestamp")),
                    DateTimeKind.Utc)
            });
        }

        return results;
    }

    private static string ResolveSelectedTag(string? tagId)
    {
        if (string.IsNullOrWhiteSpace(tagId))
        {
            return string.Empty;
        }

        return tagId.Trim();
    }

   

                private static (DateTime fromUtc, DateTime toUtc, string resolvedTimeRange) ResolveTimeWindow(
                string? from,
                string? to,
                string? timeRange)
                {
                    var romeTimeZone = GetRomeTimeZone();
                    var nowRome = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, romeTimeZone);

                    if (DateTime.TryParse(from, out var parsedFrom) && DateTime.TryParse(to, out var parsedTo))
                    {
                        return (
                            ConvertRomeLocalToUtc(parsedFrom, romeTimeZone),
                            ConvertRomeLocalToUtc(parsedTo, romeTimeZone),
                            string.IsNullOrWhiteSpace(timeRange) ? "custom" : timeRange
                        );
                    }

                    return (timeRange ?? "today") switch
                    {
                        "today" => (
                            ConvertRomeLocalToUtc(GetStartOfDayRome(nowRome), romeTimeZone),
                            ConvertRomeLocalToUtc(nowRome, romeTimeZone),
                            "today"
                        ),
                        "yesterday" => (
                            ConvertRomeLocalToUtc(GetStartOfDayRome(nowRome).AddDays(-1), romeTimeZone),
                            ConvertRomeLocalToUtc(GetStartOfDayRome(nowRome), romeTimeZone),
                            "yesterday"
                        ),
                        "this-week" => (
                            ConvertRomeLocalToUtc(GetStartOfWeekRome(nowRome), romeTimeZone),
                            ConvertRomeLocalToUtc(nowRome, romeTimeZone),
                            "this-week"
                        ),
                        "last-week" => (
                            ConvertRomeLocalToUtc(GetStartOfWeekRome(nowRome).AddDays(-7), romeTimeZone),
                            ConvertRomeLocalToUtc(GetStartOfWeekRome(nowRome), romeTimeZone),
                            "last-week"
                        ),
                        "this-month" => (
                            ConvertRomeLocalToUtc(GetStartOfMonthRome(nowRome), romeTimeZone),
                            ConvertRomeLocalToUtc(nowRome, romeTimeZone),
                            "this-month"
                        ),
                        "this-year" => (
                            ConvertRomeLocalToUtc(GetStartOfYearRome(nowRome), romeTimeZone),
                            ConvertRomeLocalToUtc(nowRome, romeTimeZone),
                            "this-year"
                        ),
                        _ => (
                            ConvertRomeLocalToUtc(GetStartOfDayRome(nowRome), romeTimeZone),
                            ConvertRomeLocalToUtc(nowRome, romeTimeZone),
                            "today"
                        )
                    };
                }

                private static TimeZoneInfo GetRomeTimeZone()
                {
                    try
                    {
                        return TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");
                    }
                    catch
                    {
                        return TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");
                    }
                }

                private static DateTime ConvertRomeLocalToUtc(DateTime romeLocalTime, TimeZoneInfo romeTimeZone)
                {
                    var unspecifiedLocal = DateTime.SpecifyKind(romeLocalTime, DateTimeKind.Unspecified);
                    return TimeZoneInfo.ConvertTimeToUtc(unspecifiedLocal, romeTimeZone);
                }

                private static DateTime GetStartOfDayRome(DateTime nowRome)
                {
                    return new DateTime(nowRome.Year, nowRome.Month, nowRome.Day, 0, 0, 0);
                }

                private static DateTime GetStartOfWeekRome(DateTime nowRome)
                {
                    var today = nowRome.Date;
                    var diff = ((int)today.DayOfWeek + 6) % 7;
                    return today.AddDays(-diff);
                }

                private static DateTime GetStartOfMonthRome(DateTime nowRome)
                {
                    return new DateTime(nowRome.Year, nowRome.Month, 1, 0, 0, 0);
                }

                private static DateTime GetStartOfYearRome(DateTime nowRome)
                {
                    return new DateTime(nowRome.Year, 1, 1, 0, 0, 0);
                }

    private class EnergySampleRow
    {
        public double Value { get; set; }
        public DateTime Timestamp { get; set; }
    }
}