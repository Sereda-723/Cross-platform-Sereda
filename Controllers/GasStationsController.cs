using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/gas-stations")]
public class GasStationsController(FuelQualitySeredaContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.GasStations.AsNoTracking().OrderBy(item => item.Id).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await db.GasStations.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create(GasStationRequest request)
    {
        var item = new GasStation();
        if (!item.UpdateDetails(request.Name, request.City, request.Address, request.Organization))
            return BadRequest(new { message = "Заполните название, город, адрес и организацию." });

        db.GasStations.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(int id, GasStationRequest request)
    {
        var item = await db.GasStations.FindAsync(id);
        if (item is null) return NotFound();
        if (!item.UpdateDetails(request.Name, request.City, request.Address, request.Organization))
            return BadRequest(new { message = "Заполните название, город, адрес и организацию." });

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.GasStations.FindAsync(id);
        if (item is null) return NotFound();
        if (await db.QualityChecks.AnyAsync(check => check.GasStationId == id))
            return Conflict(new { message = "Сначала удалите связанные проверки качества." });

        db.GasStations.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
