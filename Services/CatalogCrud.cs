using FuelQualitySereda.Data;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Services;

// Shared persistence for catalogs; validation and relation checks remain entity-specific.
public abstract class CatalogCrud<TEntity, TRequest>(
    FuelQualitySeredaContext db,
    Func<TEntity, TRequest, bool> update,
    Func<int, Task<bool>> hasReferences,
    string invalidMessage) where TEntity : class, new()
{
    public Task<List<TEntity>> GetAllAsync() =>
        db.Set<TEntity>().AsNoTracking().OrderBy(item => EF.Property<int>(item, "Id")).ToListAsync();

    public Task<TEntity?> GetAsync(int id) =>
        db.Set<TEntity>().AsNoTracking().FirstOrDefaultAsync(item => EF.Property<int>(item, "Id") == id);

    public async Task<ServiceResult> CreateAsync(TRequest request)
    {
        var item = new TEntity();
        if (!update(item, request)) return new(ServiceStatus.Invalid, Message: invalidMessage);
        db.Set<TEntity>().Add(item);
        await db.SaveChangesAsync();
        return new(ServiceStatus.Created, db.Entry(item).Property<int>("Id").CurrentValue, item);
    }

    public async Task<ServiceResult> UpdateAsync(int id, TRequest request)
    {
        var item = await db.Set<TEntity>().FindAsync(id);
        if (item is null) return new(ServiceStatus.NotFound);
        if (!update(item, request)) return new(ServiceStatus.Invalid, Message: invalidMessage);
        await db.SaveChangesAsync();
        return new(ServiceStatus.Success);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var item = await db.Set<TEntity>().FindAsync(id);
        if (item is null) return new(ServiceStatus.NotFound);
        if (await hasReferences(id))
            return new(ServiceStatus.Conflict, Message: "Сначала удалите связанные проверки качества.");
        db.Set<TEntity>().Remove(item);
        await db.SaveChangesAsync();
        return new(ServiceStatus.Success);
    }
}
