using FuelQualitySereda.Contracts;
using FuelQualitySereda.Models;
using FuelQualitySereda.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace FuelQualitySereda.Data;

public static class AssessmentDemoData
{
    public static async Task InitializeAsync(FuelQualitySeredaContext db, AssessmentCalculator calculator)
    {
        if (await db.FuelAssessments.AnyAsync()) return;
        var samples = new[]
        {
            new AssessmentRequest { FuelCode = "ai95", LotNumber = "B-104", Supplier = "Пример из курсовой",
                Measurements = new() { ["RON"] = 97, ["MON"] = 87, ["S"] = 1.9m, ["BENZENE"] = 0.2m, ["RESIN"] = 1.4m, ["INDUCTION"] = 600 } },
            new AssessmentRequest { FuelCode = "ai95", LotNumber = "B-105", Supplier = "Пример из курсовой",
                Measurements = new() { ["RON"] = 97, ["MON"] = 87, ["S"] = 12, ["BENZENE"] = 0.2m, ["RESIN"] = 1.4m, ["INDUCTION"] = 600 } },
            new AssessmentRequest { FuelCode = "ai95", LotNumber = "B-113", Supplier = "Условный пример из курсовой",
                Measurements = new() { ["RON"] = 96.7m, ["MON"] = 87, ["S"] = 1, ["BENZENE"] = 0.2m, ["RESIN"] = 1, ["INDUCTION"] = 600 } },
            new AssessmentRequest { FuelCode = "diesel-winter", LotNumber = "D-205", Supplier = "Учебный пример",
                Measurements = new() { ["CN"] = 55, ["FLASH"] = 70, ["S"] = 1.9m, ["WATER"] = 50, ["WEAR"] = 300, ["CFPP"] = -32 } },
            new AssessmentRequest { FuelCode = "diesel-winter", LotNumber = "D-206", Supplier = "Учебный пример: неполный паспорт",
                Measurements = new() { ["CN"] = 55, ["FLASH"] = 70, ["S"] = 1.9m, ["WATER"] = 50, ["WEAR"] = 300, ["CFPP"] = null } }
        };
        for (var i = 0; i < samples.Length; i++)
        {
            calculator.Calculate(samples[i]);
            db.FuelAssessments.Add(new FuelAssessment { CreatedAtUtc = DateTime.UtcNow.AddDays(-samples.Length + i), RequestJson = JsonSerializer.Serialize(samples[i]) });
        }
        await db.SaveChangesAsync();
    }
}
