using IndustrialMonitoring.Api.Models.Alerts;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface IAlertsService
{
    AlertsResponse GetAlertsData();
}