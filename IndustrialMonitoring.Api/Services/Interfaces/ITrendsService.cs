using IndustrialMonitoring.Api.Models.Trends;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface ITrendsService
{
    TrendsResponse GetTrendsData(string? tagId, string? from, string? to, string? timeRange);
}