using IndustrialMonitoring.Api.Models.Dashboard;

namespace IndustrialMonitoring.Api.Services.Interfaces;

public interface IDashboardService
{
    DashboardResponse GetDashboardSummary();
}