using IndustrialMonitoring.Api.Models.Energy;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface IEnergyCalculationService
{
    EnergyCalculationResponse CalculateEnergyFromPower(
        string? tagId,
        string? from,
        string? to,
        string? timeRange);
}