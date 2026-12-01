using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Data;

public static class SeedData
{
    public static async Task InitializeAsync(FuelQualitySeredaContext db)
    {
        if (!await db.FuelGrades.AnyAsync())
        {
            foreach (var name in new[] { "АИ-92", "АИ-95", "АИ-98", "ДТ" })
            {
                var fuel = new FuelGrade();
                fuel.UpdateDetails(name, name == "ДТ" ? "Дизельное топливо" : "Бензин", null);
                db.FuelGrades.Add(fuel);
            }
            await db.SaveChangesAsync();
        }

        if (await db.GasStations.AnyAsync()) return;

        var first = new GasStation();
        first.UpdateDetails("Учебная АЗС № 1", "Москва", "Учебная улица, 1", "Учебная сеть");
        var second = new GasStation();
        second.UpdateDetails("Учебная АЗС № 2", "Москва", "Учебная улица, 2", "Учебная сеть");
        db.GasStations.AddRange(first, second);
        await db.SaveChangesAsync();

        var fuelId = await db.FuelGrades.OrderBy(f => f.Id).Select(f => f.Id).FirstAsync();
        foreach (var result in Enum.GetValues<QualityCheckResult>())
        {
            var check = new QualityCheck();
            check.RecordResult(fuelId, first.Id, DateTimeOffset.UtcNow.AddDays(-1), result,
                result == QualityCheckResult.Failed ? "Учебный пример несоответствия." : null);
            db.QualityChecks.Add(check);
        }
        await db.SaveChangesAsync();
    }
}
