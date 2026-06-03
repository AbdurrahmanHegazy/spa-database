using IndustrialMonitoring.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace IndustrialMonitoring.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnergyCalculationController : ControllerBase
{
    private readonly IEnergyCalculationService _energyCalculationService;

    public EnergyCalculationController(IEnergyCalculationService energyCalculationService)
    {
        _energyCalculationService = energyCalculationService;
    }

    [HttpGet]
    public IActionResult Calculate(
        [FromQuery] string? tagId,
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? timeRange)
    {
        var result = _energyCalculationService.CalculateEnergyFromPower(tagId, from, to, timeRange);
        return Ok(result);
    }
}