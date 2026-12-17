using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

public class GasStationService(FuelQualitySeredaContext db)
{
    public async Task<List<GasStation>> GetAllAsync()
    {
        return await db.GasStations
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .ToListAsync();
    }

    public async Task<GasStation?> GetAsync(int id)
    {
        return await db.GasStations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);
    }

    public async Task<ServiceResult> CreateAsync(
        GasStationRequest request)
    {
        var item = new GasStation();

        if (!item.UpdateDetails(
            request.Name,
            request.City,
            request.Address,
            request.Organization))
        {
            return new(ServiceStatus.Invalid,
                Message: "Заполните название, город, адрес и организацию.");
        }

        db.GasStations.Add(item);
        await db.SaveChangesAsync();

        return new(ServiceStatus.Created, item.Id, item);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id, GasStationRequest request)
    {
        var item = await db.GasStations.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        if (!item.UpdateDetails(
            request.Name,
            request.City,
            request.Address,
            request.Organization))
        {
            return new(ServiceStatus.Invalid,
                Message: "Заполните название, город, адрес и организацию.");
        }

        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var item = await db.GasStations.FindAsync(id);

        if (item is null)
            return new(ServiceStatus.NotFound);

        if (await db.QualityChecks
            .AnyAsync(check => check.GasStationId == id))
        {
            return new(ServiceStatus.Conflict,
                Message: "Сначала удалите связанные проверки качества.");
        }

        db.GasStations.Remove(item);
        await db.SaveChangesAsync();

        return new(ServiceStatus.Success);
    }
}