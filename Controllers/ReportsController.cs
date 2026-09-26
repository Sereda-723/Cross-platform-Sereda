using ArmWrestlingSereda.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArmWrestlingSereda.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ArmWrestlingSeredaContext _context;

    public ReportsController(ArmWrestlingSeredaContext context) => _context = context;

    [HttpGet("tournaments/{id:int}/participants")]
    public async Task<IActionResult> TournamentParticipants(int id)
    {
        if (!await _context.Tournaments.AnyAsync(t => t.Id == id)) return NotFound();

        var rows = await _context.Participations.AsNoTracking()
            .Where(p => p.TournamentId == id)
            .OrderBy(p => p.Place == null)
            .ThenBy(p => p.Place)
            .ThenBy(p => p.Armwrestler.Name)
            .Select(p => new
            {
                p.ArmwrestlerId,
                Athlete = p.Armwrestler.Name,
                p.Armwrestler.Country,
                p.Armwrestler.Weight,
                p.Place,
                Tournament = p.Tournament.Name
            })
            .ToListAsync();
        return Ok(rows);
    }

    [HttpGet("athletes/{id:int}/results")]
    public async Task<IActionResult> AthleteResults(int id)
    {
        if (!await _context.Armwrestler.AnyAsync(a => a.Id == id)) return NotFound();

        var rows = await _context.Participations.AsNoTracking()
            .Where(p => p.ArmwrestlerId == id)
            .OrderByDescending(p => p.Tournament.StartsAtUtc)
            .Select(p => new
            {
                Athlete = p.Armwrestler.Name,
                Tournament = p.Tournament.Name,
                p.Tournament.City,
                p.Tournament.StartsAtUtc,
                p.Place
            })
            .ToListAsync();
        return Ok(rows);
    }

    [HttpGet("countries/{country}/podium")]
    public async Task<IActionResult> CountryPodium(string country)
    {
        var rows = await _context.Participations.AsNoTracking()
            .Where(p => p.Armwrestler.Country == country && p.Place != null && p.Place <= 3)
            .OrderBy(p => p.Place)
            .Select(p => new
            {
                Athlete = p.Armwrestler.Name,
                p.Armwrestler.Country,
                Tournament = p.Tournament.Name,
                p.Place
            })
            .ToListAsync();
        return Ok(rows);
    }

    [HttpGet("tournaments/{id:int}/summary")]
    public async Task<IActionResult> TournamentSummary(int id)
    {
        var tournament = await _context.Tournaments.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
        if (tournament is null) return NotFound();

        var participants = await _context.Participations.AsNoTracking()
            .Where(p => p.TournamentId == id)
            .Select(p => new { p.Armwrestler.Country, p.Place })
            .ToListAsync();

        return Ok(new
        {
            tournament.Id,
            tournament.Name,
            Participants = participants.Count,
            PrizeWinners = participants.Count(p => p.Place is >= 1 and <= 3),
            Countries = participants
                .Where(p => !string.IsNullOrWhiteSpace(p.Country))
                .GroupBy(p => p.Country)
                .Select(group => new { Country = group.Key, Count = group.Count() })
                .OrderByDescending(group => group.Count)
                .ToList()
        });
    }
}
