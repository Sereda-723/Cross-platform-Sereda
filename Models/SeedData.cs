using FuelQualitySereda.Data;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Models;

public static class SeedData
{
    public static void Initialize(IServiceProvider serviceProvider)
    {
        using var context = new FuelQualitySeredaContext(
            serviceProvider.GetRequiredService<DbContextOptions<FuelQualitySeredaContext>>());

        if (context.FuelGrades.Any()) return;

        context.FuelGrades.AddRange(
            new FuelGrade { Name = "АИ-92", FuelType = "Бензин", Description = "Автомобильный бензин марки АИ-92." },
            new FuelGrade { Name = "АИ-95", FuelType = "Бензин", Description = "Автомобильный бензин марки АИ-95." },
            new FuelGrade { Name = "АИ-98", FuelType = "Бензин", Description = "Автомобильный бензин марки АИ-98." },
            new FuelGrade { Name = "ДТ", FuelType = "Дизельное топливо", Description = "Топливо для дизельных двигателей." });
        context.SaveChanges();
    }
}
