using ArmWrestlingSereda.Contracts;
using ArmWrestlingSereda.Data;
using ArmWrestlingSereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArmWrestlingSereda.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TournamentsController : ControllerBase
{
    private readonly ArmWrestlingSeredaContext _context;

    public TournamentsController(ArmWrestlingSeredaContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TournamentResponse>>> GetAll([FromQuery] bool? upcoming)
    {
        var now = DateTime.UtcNow;
        var query = _context.Tournaments.AsNoTracking().AsQueryable();
        if (upcoming.HasValue)
            query = upcoming.Value
                ? query.Where(t => t.StartsAtUtc > now)
                : query.Where(t => t.StartsAtUtc <= now);

        var tournaments = await query.OrderBy(t => t.StartsAtUtc).ToListAsync();
        return Ok(tournaments.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TournamentResponse>> Get(int id)
    {
        var tournament = await _context.Tournaments.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
        return tournament is null ? NotFound() : Ok(ToResponse(tournament));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<TournamentResponse>> Create(TournamentRequest request)
    {
        if (!ValidDate(request.StartsAtUtc) ||
            string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.City))
            return BadRequest(new { message = "Укажите название, город и дату в UTC (суффикс Z)." });

        var tournament = new Tournament();
        Apply(tournament, request);
        _context.Tournaments.Add(tournament);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = tournament.Id }, ToResponse(tournament));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, TournamentRequest request)
    {
        if (!ValidDate(request.StartsAtUtc) ||
            string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.City))
            return BadRequest(new { message = "Укажите название, город и дату в UTC (суффикс Z)." });

        var tournament = await _context.Tournaments.FindAsync(id);
        if (tournament is null) return NotFound();
        Apply(tournament, request);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var tournament = await _context.Tournaments.FindAsync(id);
        if (tournament is null) return NotFound();
        if (await _context.Participations.AnyAsync(p => p.TournamentId == id))
            return Conflict(new { message = "Сначала удалите участия в турнире." });

        _context.Tournaments.Remove(tournament);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static bool ValidDate(DateTime date) =>
        date != default && date.Kind == DateTimeKind.Utc;

    private static TournamentResponse ToResponse(Tournament t) =>
        new(t.Id, t.Name, t.City,
            DateTime.SpecifyKind(t.StartsAtUtc, DateTimeKind.Utc),
            t.IsRegistrationOpen(DateTime.UtcNow));

    private static void Apply(Tournament tournament, TournamentRequest request)
    {
        tournament.Name = request.Name.Trim();
        tournament.City = request.City.Trim();
        tournament.StartsAtUtc = request.StartsAtUtc;
    }
}
