using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class FuelGradeService(FuelQualitySeredaContext db)
{
    public async Task<List<FuelGrade>> GetAllAsync()
    {
        return await db.FuelGrades
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .ToListAsync();
    }

    public async Task<FuelGrade?> GetAsync(int id)
    {
        return await db.FuelGrades
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
    }

    public async Task<ServiceResult> CreateAsync(
        FuelGradeRequest request)
    {
        var item = new FuelGrade();

        if (!item.UpdateDetails(
            request.Name,
            request.FuelType,
            request.Description))
        {
            return new(ServiceStatus.Invalid,
                Message: "Укажите название и допустимый вид топлива.");
        }

        db.FuelGrades.Add(item);
        await db.SaveChangesAsync();

        return new(ServiceStatus.Created, item.Id, item);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id, FuelGradeRequest request)
    {
        var item = await db.FuelGrades.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        if (!item.UpdateDetails(
            request.Name,
            request.FuelType,
            request.Description))
        {
            return new(ServiceStatus.Invalid,
                Message: "Укажите название и допустимый вид топлива.");
        }

        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var item = await db.FuelGrades.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        if (await db.QualityChecks
            .AnyAsync(check => check.FuelGradeId == id))
        {
            return new(ServiceStatus.Conflict,
                Message: "Сначала удалите связанные проверки качества.");
        }

        db.FuelGrades.Remove(item);
        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }
}