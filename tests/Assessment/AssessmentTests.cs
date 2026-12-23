using System.Text;
using System.Xml.Linq;
using FuelQualitySereda.Contracts;
using FuelQualitySereda.Data;
using FuelQualitySereda.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FuelQuality.Tests;

public class AssessmentTests
{
    private readonly AssessmentCalculator calculator = new();
    private static AssessmentRequest Sample(string lot = "B-104", decimal sulfur = 1.9m,
        Dictionary<string, decimal>? weights = null) => new()
    {
        FuelCode = "ai95", LotNumber = lot, Weights = weights,
        Measurements = new() { ["RON"] = 97, ["MON"] = 87, ["S"] = sulfur,
            ["BENZENE"] = .2m, ["RESIN"] = 1.4m, ["INDUCTION"] = 600 }
    };

    [Theory]
    [InlineData(1.9, 9.7, "Passed", 0)]
    [InlineData(12, 7.9, "Failed", 1)]
    public void CourseworkExamples(decimal sulfur, decimal expected, string status, int violations)
    {
        var result = calculator.Calculate(Sample(sulfur: sulfur));
        Assert.Equal(expected, result.Score);
        Assert.Equal(status, result.Status);
        Assert.Equal(violations, result.ViolationCount);
        Assert.Equal(sulfur > 10 ? 2m : null, result.Indicators.Single(i => i.Rule.Code == "S").Deviation);
    }

    [Fact]
    public void LimitsPassWithZeroAndTargetsClampToTen()
    {
        var rules = AssessmentCalculator.Rules[0];
        var request = new AssessmentRequest { FuelCode = "ai95", LotNumber = "boundary",
            Measurements = rules.Indicators.ToDictionary(i => i.Code, i => (decimal?)i.Limit) };
        var result = calculator.Calculate(request);
        Assert.Equal("Passed", result.Status); Assert.Equal(0m, result.Score);
        foreach (var rule in rules.Indicators) request.Measurements[rule.Code] = rule.Target;
        Assert.Equal(10m, calculator.Calculate(request).Score);
        request.Measurements["RON"] = 110;
        Assert.Equal(10m, calculator.Calculate(request).Score);
    }

    [Fact]
    public void MissingAndMeasuredZeroHaveDifferentMeaning()
    {
        var request = Sample(); request.Measurements.Remove("S");
        Assert.Null(calculator.Calculate(request).Score);
        Assert.Equal("Incomplete", calculator.Calculate(request).Status);
        request.Measurements["S"] = 0;
        Assert.Equal(10m, calculator.Calculate(request).Indicators.Single(i => i.Rule.Code == "S").Score);
        request.Measurements["RON"] = null; request.Measurements["S"] = 12;
        var both = calculator.Calculate(request);
        Assert.Null(both.Score); Assert.Equal("Failed", both.Status); Assert.Equal(1, both.MissingCount);
    }

    [Fact]
    public void ZeroWeightDoesNotHideViolation()
    {
        var weights = AssessmentCalculator.Rules[0].Indicators.ToDictionary(i => i.Code, i => i.Code == "S" ? 0m : 1m);
        Assert.Equal("Failed", calculator.Calculate(Sample(sulfur: 12, weights: weights)).Status);
        Assert.Equal(1m, calculator.Calculate(Sample(weights: weights)).Indicators.Sum(i => i.Weight));
    }

    [Fact]
    public void RejectsUnknownProfileIndicatorsWeightsAndImpossibleValues()
    {
        Assert.Throws<ArgumentException>(() => calculator.Calculate(new AssessmentRequest { FuelCode = "unknown", LotNumber = "x" }));
        Assert.Throws<ArgumentException>(() => calculator.Calculate(Sample(lot: "   ")));
        var request = Sample(); request.Measurements["TYPO"] = 1;
        Assert.Throws<ArgumentException>(() => calculator.Calculate(request));
        request = Sample(); request.Measurements["S"] = -1;
        Assert.Throws<ArgumentException>(() => calculator.Calculate(request));
        Assert.Throws<ArgumentException>(() => calculator.Calculate(Sample(weights: new() { ["S"] = 1 })));
        var weights = AssessmentCalculator.Rules[0].Indicators.ToDictionary(i => i.Code, _ => 0m);
        Assert.Throws<ArgumentException>(() => calculator.Calculate(Sample(weights: weights)));
    }

    [Fact]
    public void DieselMissingTemperatureKeepsScoreEmpty()
    {
        var rules = AssessmentCalculator.Rules[1];
        var request = new AssessmentRequest { FuelCode = rules.Code, LotNumber = "D-206",
            Measurements = rules.Indicators.ToDictionary(i => i.Code, i => (decimal?)i.Target) };
        Assert.Equal(10m, calculator.Calculate(request).Score);
        request.Measurements["CFPP"] = null;
        Assert.Null(calculator.Calculate(request).Score);
        request.Measurements["CFPP"] = -19;
        Assert.Equal("Failed", calculator.Calculate(request).Status);
    }

    [Fact]
    public void XmlEscapesUserContentAndCsvProtectsSpreadsheetCells()
    {
        var result = calculator.Calculate(Sample(lot: "=1+2<&\""));
        var document = XDocument.Parse(Encoding.UTF8.GetString(AssessmentExport.Xml(result)).TrimStart('\uFEFF'));
        Assert.Equal(result.LotNumber, document.Root!.Element("LotNumber")!.Value);
        Assert.Equal("9.7", document.Root.Element("Score")!.Value);
        Assert.Equal(6, document.Descendants("Indicator").Count());
        Assert.Contains("\"'=1+2<&\"\"\"", Encoding.UTF8.GetString(AssessmentExport.Csv(result)));
        Assert.Contains(";9,7;", Encoding.UTF8.GetString(AssessmentExport.Csv(result)));
        var missing = Sample(); missing.Measurements["S"] = null;
        var xml = XDocument.Parse(Encoding.UTF8.GetString(AssessmentExport.Xml(calculator.Calculate(missing))).TrimStart('\uFEFF'));
        Assert.Equal("", xml.Root!.Element("Score")!.Value);
    }

    [Fact]
    public async Task PersistenceLatestRecheckAndCommonWeights()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fuel-assessment-{Guid.NewGuid()}.db");
        var options = new DbContextOptionsBuilder<FuelQualitySeredaContext>().UseSqlite($"Data Source={path}").Options;
        try
        {
            int firstId;
            await using (var db = new FuelQualitySeredaContext(options))
            {
                await db.Database.EnsureCreatedAsync();
                var service = new AssessmentService(db, calculator);
                firstId = (await service.CreateAsync(Sample())).Id!.Value;
                var alternate = Sample(lot: "B-113"); alternate.Measurements["RON"] = 96.7m;
                alternate.Measurements["S"] = 1; alternate.Measurements["RESIN"] = 1;
                await service.CreateAsync(alternate);
                await service.CreateAsync(Sample(lot: "B-105", sulfur: 12));
                Assert.Equal("B-104", (await service.CompareAsync("ai95", "profile"))[0].LotNumber);
                Assert.Equal("B-113", (await service.CompareAsync("ai95", "equal"))[0].LotNumber);
                // Different saved weights must not affect comparison's common weighting.
                await service.CreateAsync(Sample(weights: AssessmentCalculator.Rules[0].Indicators.ToDictionary(i => i.Code, _ => 1m)));
                Assert.Equal(9.7m, (await service.CompareAsync("ai95", "profile"))[0].Score);
            }
            await using (var reopened = new FuelQualitySeredaContext(options))
            {
                var service = new AssessmentService(reopened, calculator);
                var saved = await service.GetAsync(firstId);
                Assert.Equal(9.7m, saved!.Score); Assert.Equal(DateTimeKind.Utc, saved.CreatedAtUtc!.Value.Kind);
                await service.CreateAsync(Sample(lot: " b-104 ", sulfur: 12));
                Assert.Single(await service.CompareAsync("ai95", "profile"));
                Assert.Equal("B-113", (await service.CompareAsync("ai95", "profile"))[0].LotNumber);
                Assert.True(await service.DeleteAsync(firstId)); Assert.Null(await service.GetAsync(firstId));
                Assert.False(await service.DeleteAsync(firstId));
            }
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
    }
}
