using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/quality-checks")]
public class QualityChecksController(FuelQualitySeredaContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.QualityChecks.OrderBy(c => c.Id).Select(c => new
        {
            c.Id, c.FuelGradeId, c.GasStationId, c.CheckedAtUtc, c.Result, c.Comment
        }).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await db.QualityChecks.Where(c => c.Id == id).Select(c => new
        {
            c.Id, c.FuelGradeId, c.GasStationId, c.CheckedAtUtc, c.Result, c.Comment
        }).FirstOrDefaultAsync();
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create(QualityCheckRequest request)
    {
        var item = new QualityCheck();
        if (!item.RecordResult(request.FuelGradeId, request.GasStationId,
            request.CheckedAt, request.Result, request.Comment))
            return BadRequest(new { message = "Проверьте дату и результат. Для Failed укажите причину." });
        if (!await db.FuelGrades.AnyAsync(f => f.Id == request.FuelGradeId) ||
            !await db.GasStations.AnyAsync(s => s.Id == request.GasStationId))
            return BadRequest(new { message = "Марка топлива или АЗС не найдена." });

        db.QualityChecks.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = item.Id }, new
        {
            item.Id, item.FuelGradeId, item.GasStationId, item.CheckedAtUtc, item.Result, item.Comment
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, QualityCheckRequest request)
    {
        var item = await db.QualityChecks.FindAsync(id);
        if (item is null) return NotFound();
        if (!item.RecordResult(request.FuelGradeId, request.GasStationId,
            request.CheckedAt, request.Result, request.Comment))
            return BadRequest(new { message = "Проверьте дату и результат. Для Failed укажите причину." });
        if (!await db.FuelGrades.AnyAsync(f => f.Id == request.FuelGradeId) ||
            !await db.GasStations.AnyAsync(s => s.Id == request.GasStationId))
            return BadRequest(new { message = "Марка топлива или АЗС не найдена." });

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.QualityChecks.FindAsync(id);
        if (item is null) return NotFound();
        db.QualityChecks.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
