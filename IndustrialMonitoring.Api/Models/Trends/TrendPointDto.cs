namespace IndustrialMonitoring.Api.Models.Trends;

public class TrendPointDto
{
    public string Time { get; set; } = string.Empty;
    public string XAxisLabel { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
}