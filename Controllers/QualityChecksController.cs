using FuelQualitySereda.Contracts;
using FuelQualitySereda.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController]
[Route("api/quality-checks")]
public class QualityChecksController(
    QualityCheckService service) : ServiceController
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await service.GetAsync(id);

        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Create(
        QualityCheckRequest request)
    {
        return Respond(await service.CreateAsync(request));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(
        int id, QualityCheckRequest request)
    {
        return Respond(await service.UpdateAsync(id, request));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id)
    {
        return Respond(await service.DeleteAsync(id));
    }
}