using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class ReportsService(FuelQualitySeredaContext db)
{
    public async Task<List<CheckReportResponse>?> StationChecksAsync(
        int id)
    {
        if (!await db.GasStations.AnyAsync(s => s.Id == id))
            return null;

        return await BuildReportAsync(
            db.QualityChecks.Where(c => c.GasStationId == id));
    }

    public async Task<List<CheckReportResponse>?> FuelChecksAsync(
        int id)
    {
        if (!await db.FuelGrades.AnyAsync(f => f.Id == id))
            return null;

        return await BuildReportAsync(
            db.QualityChecks.Where(c => c.FuelGradeId == id));
    }

    public async Task<List<CheckReportResponse>> FailedChecksAsync()
    {
        return await BuildReportAsync(
            db.QualityChecks.Where(
                c => c.Result == QualityCheckResult.Failed));
    }

    public async Task<List<StationSummaryResponse>> StationSummaryAsync()
    {
        return await db.GasStations
            .OrderBy(s => s.Id)
            .Select(s => new StationSummaryResponse(
                s.Id,
                s.Name,
                s.City,

                db.QualityChecks.Count(
                    c => c.GasStationId == s.Id),

                db.QualityChecks.Count(
                    c => c.GasStationId == s.Id &&
                    c.Result == QualityCheckResult.Passed),

                db.QualityChecks.Count(
                    c => c.GasStationId == s.Id &&
                    c.Result == QualityCheckResult.Failed),

                db.QualityChecks.Count(
                    c => c.GasStationId == s.Id &&
                    c.Result == QualityCheckResult.NotRecorded)))
            .ToListAsync();
    }

    private static async Task<List<CheckReportResponse>> BuildReportAsync(
        IQueryable<QualityCheck> query)
    {
        return await query
            .OrderByDescending(c => c.CheckedAtUtc)
            .ThenBy(c => c.Id)
            .Select(c => new CheckReportResponse(
                c.Id,
                c.FuelGrade.Name,
                c.GasStation.Name,
                c.CheckedAtUtc,
                c.Result,
                c.Comment))
            .ToListAsync();
    }
}