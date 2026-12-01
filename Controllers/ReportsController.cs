using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController(FuelQualitySeredaContext db) : ControllerBase
{
    [HttpGet("stations/{id:int}/checks")]
    public async Task<IActionResult> StationChecks(int id)
    {
        if (!await db.GasStations.AnyAsync(s => s.Id == id)) return NotFound();
        return Ok(await db.QualityChecks.Where(c => c.GasStationId == id)
            .OrderByDescending(c => c.CheckedAtUtc).ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id, Fuel = c.FuelGrade.Name, Station = c.GasStation.Name,
                c.CheckedAtUtc, c.Result, c.Comment
            }).ToListAsync());
    }

    [HttpGet("fuel-grades/{id:int}/checks")]
    public async Task<IActionResult> FuelChecks(int id)
    {
        if (!await db.FuelGrades.AnyAsync(f => f.Id == id)) return NotFound();
        return Ok(await db.QualityChecks.Where(c => c.FuelGradeId == id)
            .OrderByDescending(c => c.CheckedAtUtc).ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id, Fuel = c.FuelGrade.Name, Station = c.GasStation.Name,
                c.CheckedAtUtc, c.Result, c.Comment
            }).ToListAsync());
    }

    [HttpGet("failed-checks")]
    public async Task<IActionResult> FailedChecks() =>
        Ok(await db.QualityChecks.Where(c => c.Result == QualityCheckResult.Failed)
            .OrderByDescending(c => c.CheckedAtUtc).ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id, Fuel = c.FuelGrade.Name, Station = c.GasStation.Name,
                c.CheckedAtUtc, c.Result, c.Comment
            }).ToListAsync());

    [HttpGet("station-summary")]
    public async Task<IActionResult> StationSummary() =>
        Ok(await db.GasStations.OrderBy(s => s.Id).Select(s => new
        {
            s.Id, s.Name, s.City,
            Total = db.QualityChecks.Count(c => c.GasStationId == s.Id),
            Passed = db.QualityChecks.Count(c => c.GasStationId == s.Id && c.Result == QualityCheckResult.Passed),
            Failed = db.QualityChecks.Count(c => c.GasStationId == s.Id && c.Result == QualityCheckResult.Failed),
            NotRecorded = db.QualityChecks.Count(c => c.GasStationId == s.Id && c.Result == QualityCheckResult.NotRecorded)
        }).ToListAsync());
}
