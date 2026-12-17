using FuelQualitySereda.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController(
    ReportsService service) : ControllerBase
{
    [HttpGet("stations/{id:int}/checks")]
    public async Task<IActionResult> StationChecks(int id)
    {
        var result = await service.StationChecksAsync(id);

        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("fuel-grades/{id:int}/checks")]
    public async Task<IActionResult> FuelChecks(int id)
    {
        var result = await service.FuelChecksAsync(id);

        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("failed-checks")]
    public async Task<IActionResult> FailedChecks()
    {
        return Ok(await service.FailedChecksAsync());
    }

    [HttpGet("station-summary")]
    public async Task<IActionResult> StationSummary()
    {
        return Ok(await service.StationSummaryAsync());
    }
}