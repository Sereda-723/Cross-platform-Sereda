using FuelQualitySereda.Contracts;
using FuelQualitySereda.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

[ApiController, Authorize, Route("api/assessment")]
public class AssessmentsController(AssessmentCalculator calculator, AssessmentService service) : ControllerBase
{
    [HttpGet("rules")]
    public IActionResult Rules() => Ok(AssessmentCalculator.Rules);

    [HttpPost("preview")]
    public IActionResult Preview(AssessmentRequest request)
    {
        try { return Ok(calculator.Calculate(request)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("checks")]
    public async Task<IActionResult> GetAll() => Ok(await service.GetAllAsync());

    [HttpGet("checks/{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await service.GetAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("checks"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Create(AssessmentRequest request)
    {
        try
        {
            var item = await service.CreateAsync(request);
            return CreatedAtAction(nameof(Get), new { id = item.Id }, item);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("checks/{id:int}"), Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(int id) => await service.DeleteAsync(id) ? NoContent() : NotFound();

    [HttpGet("comparison")]
    public async Task<IActionResult> Compare([FromQuery] string fuelCode, [FromQuery] string mode = "profile")
    {
        try { return Ok(await service.CompareAsync(fuelCode, mode)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("checks/{id:int}/export")]
    public async Task<IActionResult> Export(int id, [FromQuery] string format = "xml")
    {
        var item = await service.GetAsync(id);
        if (item is null) return NotFound();
        return format switch
        {
            "xml" => File(AssessmentExport.Xml(item), "application/xml", $"fuel-check-{id}.xml"),
            "csv" => File(AssessmentExport.Csv(item), "text/csv; charset=utf-8", $"fuel-check-{id}.csv"),
            _ => BadRequest(new { message = "Выберите XML или CSV." })
        };
    }
}
