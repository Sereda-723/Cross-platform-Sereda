using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/fuel-grades")]
public class FuelGradesController(FuelQualitySeredaContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.FuelGrades.AsNoTracking().OrderBy(item => item.Id).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await db.FuelGrades.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create(FuelGradeRequest request)
    {
        var item = new FuelGrade();
        if (!item.UpdateDetails(request.Name, request.FuelType, request.Description))
            return BadRequest(new { message = "Укажите название и допустимый вид топлива." });

        db.FuelGrades.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, FuelGradeRequest request)
    {
        var item = await db.FuelGrades.FindAsync(id);
        if (item is null) return NotFound();
        if (!item.UpdateDetails(request.Name, request.FuelType, request.Description))
            return BadRequest(new { message = "Укажите название и допустимый вид топлива." });

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.FuelGrades.FindAsync(id);
        if (item is null) return NotFound();
        if (await db.QualityChecks.AnyAsync(check => check.FuelGradeId == id))
            return Conflict(new { message = "Сначала удалите связанные проверки качества." });

        db.FuelGrades.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
