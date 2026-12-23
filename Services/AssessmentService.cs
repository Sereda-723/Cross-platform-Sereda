using System.Text.Json;
using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class AssessmentService(FuelQualitySeredaContext db, AssessmentCalculator calculator)
{
    public async Task<List<AssessmentResponse>> GetAllAsync() =>
        (await db.FuelAssessments.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
        .Select(Read).ToList();

    public async Task<AssessmentResponse?> GetAsync(int id)
    {
        var row = await db.FuelAssessments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return row is null ? null : Read(row);
    }

    public async Task<AssessmentResponse> CreateAsync(AssessmentRequest request)
    {
        var result = calculator.Calculate(request);
        var row = new FuelAssessment
        {
            CreatedAtUtc = DateTime.UtcNow,
            RequestJson = JsonSerializer.Serialize(request)
        };
        db.FuelAssessments.Add(row);
        await db.SaveChangesAsync();
        return result with { Id = row.Id, CreatedAtUtc = DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc) };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var row = await db.FuelAssessments.FindAsync(id);
        if (row is null) return false;
        db.FuelAssessments.Remove(row);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<AssessmentResponse>> CompareAsync(string fuelCode, string mode)
    {
        var rule = AssessmentCalculator.Rules.FirstOrDefault(r => r.Code == fuelCode)
            ?? throw new ArgumentException("Выберите марку топлива.");
        if (mode is not ("profile" or "equal")) throw new ArgumentException("Неизвестный набор весов.");
        // Select the latest check BEFORE filtering for compliance. A failed recheck excludes the lot.
        var latest = (await GetAllAsync()).Where(r => r.FuelCode == fuelCode)
            .GroupBy(r => r.LotNumber, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        var weights = rule.Indicators.ToDictionary(i => i.Code, i => mode == "equal" ? 1m : i.Weight);
        return latest.Where(r => r.Status == "Passed" && r.Score.HasValue)
            .Select(r => calculator.Calculate(new AssessmentRequest
            {
                FuelCode = r.FuelCode, LotNumber = r.LotNumber, Supplier = r.Supplier, Comment = r.Comment,
                Measurements = r.Indicators.ToDictionary(i => i.Rule.Code, i => i.Value), Weights = weights
            }) with { Id = r.Id, CreatedAtUtc = r.CreatedAtUtc })
            .OrderByDescending(r => r.Score).ThenBy(r => r.LotNumber).ToList();
    }

    private AssessmentResponse Read(FuelAssessment row)
    {
        if (row.RuleVersion != "coursework-v1") throw new InvalidOperationException("Неизвестная версия правил расчёта.");
        var request = JsonSerializer.Deserialize<AssessmentRequest>(row.RequestJson)!;
        var result = calculator.Calculate(request);
        // Hide legacy seed labels without changing real supplier names or stored measurements.
        var oldSeedLabel = (request.LotNumber, request.Supplier) switch
        {
            ("B-104" or "B-105", "Пример из курсовой") => true,
            ("B-113", "Условный пример из курсовой") => true,
            ("D-205", "Учебный пример") => true,
            ("D-206", "Учебный пример: неполный паспорт") => true,
            _ => false
        };
        return result with { Id = row.Id, CreatedAtUtc = DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc), Supplier = oldSeedLabel ? null : result.Supplier };
    }
}
