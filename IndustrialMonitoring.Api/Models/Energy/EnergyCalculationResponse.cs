namespace IndustrialMonitoring.Api.Models.Energy;

public class EnergyCalculationResponse
{
    public string SelectedTag { get; set; } = string.Empty;
    public string TimeRange { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;

    public int SamplesCount { get; set; }

    public string? FirstSampleTime { get; set; }
    public double? FirstSampleValue { get; set; }

    public string? LastSampleTime { get; set; }
    public double? LastSampleValue { get; set; }

    public double TotalEnergy { get; set; }
    public string PowerUnit { get; set; } = "kW";
    public string EnergyUnit { get; set; } = "kWh";

    public string? Warning { get; set; }
}