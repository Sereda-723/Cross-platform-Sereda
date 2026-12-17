using FuelQualitySereda.Services;
using Microsoft.AspNetCore.Mvc;

namespace FuelQualitySereda.Controllers;

public abstract class ServiceController : ControllerBase
{
    protected IActionResult Respond(ServiceResult result)
    {
        return result.Status switch
        {
            ServiceStatus.Created =>
                CreatedAtAction("Get",
                    new { id = result.Id }, result.Data),

            ServiceStatus.Success =>
                NoContent(),

            ServiceStatus.NotFound =>
                NotFound(),

            ServiceStatus.Invalid =>
                BadRequest(new { message = result.Message }),

            ServiceStatus.Conflict =>
                Conflict(new { message = result.Message }),

            _ => StatusCode(500)
        };
    }
}