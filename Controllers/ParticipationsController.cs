using ArmWrestlingSereda.Contracts;
using ArmWrestlingSereda.Data;
using ArmWrestlingSereda.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArmWrestlingSereda.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParticipationsController : ControllerBase
{
    private readonly ArmWrestlingSeredaContext _context;

    public ParticipationsController(ArmWrestlingSeredaContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ParticipationResponse>>> GetAll(
        [FromQuery] int? tournamentId, [FromQuery] int? athleteId)
    {
        var query = _context.Participations.AsNoTracking()
            .Include(p => p.Armwrestler)
            .Include(p => p.Tournament)
            .AsQueryable();
        if (tournamentId.HasValue)
            query = query.Where(p => p.TournamentId == tournamentId.Value);
        if (athleteId.HasValue)
            query = query.Where(p => p.ArmwrestlerId == athleteId.Value);

        var participations = await query.OrderBy(p => p.Id).ToListAsync();
        return Ok(participations.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ParticipationResponse>> Get(int id)
    {
        var participation = await _context.Participations.AsNoTracking()
            .Include(p => p.Armwrestler)
            .Include(p => p.Tournament)
            .FirstOrDefaultAsync(p => p.Id == id);
        return participation is null ? NotFound() : Ok(ToResponse(participation));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<ParticipationResponse>> Create(ParticipationRequest request)
    {
        var athlete = await _context.Armwrestler.FindAsync(request.ArmwrestlerId);
        var tournament = await _context.Tournaments.FindAsync(request.TournamentId);
        if (athlete is null || tournament is null)
            return BadRequest(new { message = "Спортсмен или турнир не найден." });
        if (!tournament.IsRegistrationOpen(DateTime.UtcNow))
            return BadRequest(new { message = "Регистрация на турнир закрыта." });
        if (await Exists(request.ArmwrestlerId, request.TournamentId))
            return Conflict(new { message = "Спортсмен уже зарегистрирован на турнир." });

        var participation = new Participation
        {
            ArmwrestlerId = athlete.Id, Armwrestler = athlete,
            TournamentId = tournament.Id, Tournament = tournament
        };
        participation.RecordPlace(request.Place);
        _context.Participations.Add(participation);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = participation.Id }, ToResponse(participation));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ParticipationRequest request)
    {
        var participation = await _context.Participations.FindAsync(id);
        if (participation is null) return NotFound();

        if (!await _context.Armwrestler.AnyAsync(a => a.Id == request.ArmwrestlerId))
            return BadRequest(new { message = "Спортсмен не найден." });
        var tournament = await _context.Tournaments.FindAsync(request.TournamentId);
        if (tournament is null)
            return BadRequest(new { message = "Турнир не найден." });
        if (participation.TournamentId != request.TournamentId &&
            !tournament.IsRegistrationOpen(DateTime.UtcNow))
            return BadRequest(new { message = "Регистрация на турнир закрыта." });
        if (await Exists(request.ArmwrestlerId, request.TournamentId, id))
            return Conflict(new { message = "Спортсмен уже зарегистрирован на турнир." });

        participation.ArmwrestlerId = request.ArmwrestlerId;
        participation.TournamentId = request.TournamentId;
        participation.RecordPlace(request.Place);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/place")]
    public async Task<IActionResult> RecordPlace(int id, PlaceRequest request)
    {
        var participation = await _context.Participations.FindAsync(id);
        if (participation is null) return NotFound();

        participation.RecordPlace(request.Place);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var participation = await _context.Participations.FindAsync(id);
        if (participation is null) return NotFound();
        _context.Participations.Remove(participation);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private Task<bool> Exists(int athleteId, int tournamentId, int exceptId = 0) =>
        _context.Participations.AnyAsync(p => p.ArmwrestlerId == athleteId &&
                                              p.TournamentId == tournamentId &&
                                              p.Id != exceptId);

    private static ParticipationResponse ToResponse(Participation p) =>
        new(p.Id, p.ArmwrestlerId, p.Armwrestler.Name,
            p.TournamentId, p.Tournament.Name, p.Place);
}
