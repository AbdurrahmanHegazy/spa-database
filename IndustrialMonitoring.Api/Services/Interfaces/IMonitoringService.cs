using IndustrialMonitoring.Api.Models.Monitoring;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface IMonitoringService
{
    MonitoringResponse GetMonitoringData();
}