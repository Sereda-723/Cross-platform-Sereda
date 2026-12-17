using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class QualityCheckService(FuelQualitySeredaContext db)
{
    public async Task<List<QualityCheckResponse>> GetAllAsync()
    {
        return await db.QualityChecks
            .OrderBy(c => c.Id)
            .Select(c => new QualityCheckResponse(
                c.Id,
                c.FuelGradeId,
                c.GasStationId,
                c.CheckedAtUtc,
                c.Result,
                c.Comment))
            .ToListAsync();
    }

    public async Task<QualityCheckResponse?> GetAsync(int id)
    {
        return await db.QualityChecks
            .Where(c => c.Id == id)
            .Select(c => new QualityCheckResponse(
                c.Id,
                c.FuelGradeId,
                c.GasStationId,
                c.CheckedAtUtc,
                c.Result,
                c.Comment))
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> CreateAsync(
        QualityCheckRequest request)
    {
        var item = new QualityCheck();

        if (!item.RecordResult(
            request.FuelGradeId,
            request.GasStationId,
            request.CheckedAt,
            request.Result,
            request.Comment))
        {
            return new(ServiceStatus.Invalid,
                Message: "Проверьте дату и результат. Для Failed укажите причину.");
        }

        if (!await ReferencesExistAsync(request))
        {
            return new(ServiceStatus.Invalid,
                Message: "Марка топлива или АЗС не найдена.");
        }

        db.QualityChecks.Add(item);
        await db.SaveChangesAsync();

        var response = new QualityCheckResponse(
            item.Id,
            item.FuelGradeId,
            item.GasStationId,
            item.CheckedAtUtc,
            item.Result,
            item.Comment);

        return new(ServiceStatus.Created, item.Id, response);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id, QualityCheckRequest request)
    {
        var item = await db.QualityChecks.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        if (!item.RecordResult(
            request.FuelGradeId,
            request.GasStationId,
            request.CheckedAt,
            request.Result,
            request.Comment))
        {
            return new(ServiceStatus.Invalid,
                Message: "Проверьте дату и результат. Для Failed укажите причину.");
        }

        if (!await ReferencesExistAsync(request))
        {
            return new(ServiceStatus.Invalid,
                Message: "Марка топлива или АЗС не найдена.");
        }

        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var item = await db.QualityChecks.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        db.QualityChecks.Remove(item);
        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }

    private async Task<bool> ReferencesExistAsync(
        QualityCheckRequest request)
    {
        return await db.FuelGrades
            .AnyAsync(f => f.Id == request.FuelGradeId)
            &&
            await db.GasStations
            .AnyAsync(s => s.Id == request.GasStationId);
    }
}