using ArmWrestlingSereda.Contracts;
using ArmWrestlingSereda.Data;
using ArmWrestlingSereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArmWrestlingSereda.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AthletesController : ControllerBase
{
    private readonly ArmWrestlingSeredaContext _context;

    public AthletesController(ArmWrestlingSeredaContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AthleteResponse>>> GetAll([FromQuery] string? country)
    {
        var query = _context.Armwrestler.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(country))
            query = query.Where(a => a.Country == country);

        var athletes = await query.OrderBy(a => a.Id).ToListAsync();
        return Ok(athletes.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AthleteResponse>> Get(int id)
    {
        var athlete = await _context.Armwrestler.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        return athlete is null ? NotFound() : Ok(ToResponse(athlete));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<AthleteResponse>> Create(AthleteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Country))
            return BadRequest(new { message = "Имя и страна не могут состоять из пробелов." });

        var athlete = new Armwrestler();
        Apply(athlete, request);
        _context.Armwrestler.Add(athlete);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = athlete.Id }, ToResponse(athlete));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AthleteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Country))
            return BadRequest(new { message = "Имя и страна не могут состоять из пробелов." });

        var athlete = await _context.Armwrestler.FindAsync(id);
        if (athlete is null) return NotFound();

        Apply(athlete, request);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var athlete = await _context.Armwrestler.FindAsync(id);
        if (athlete is null) return NotFound();
        if (await _context.Participations.AnyAsync(p => p.ArmwrestlerId == id))
            return Conflict(new { message = "Сначала удалите участия спортсмена." });

        _context.Armwrestler.Remove(athlete);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static AthleteResponse ToResponse(Armwrestler a) =>
        new(a.Id, a.Name, a.Country, a.Age, a.Weight, a.Wins, a.PreferredArm,
            a.GetWeightCategory());

    private static void Apply(Armwrestler athlete, AthleteRequest request)
    {
        athlete.Name = request.Name.Trim();
        athlete.Country = request.Country.Trim();
        athlete.Age = request.Age;
        athlete.Weight = request.Weight;
        athlete.Wins = request.Wins;
        athlete.PreferredArm = request.PreferredArm;
    }
}
