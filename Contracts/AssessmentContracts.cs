using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Contracts;

public sealed class AssessmentRequest
{
    [Required, StringLength(50)] public string FuelCode { get; init; } = "";
    [Required, StringLength(100)] public string LotNumber { get; init; } = "";
    [StringLength(200)] public string? Supplier { get; init; }
    [StringLength(1000)] public string? Comment { get; init; }
    [Required] public Dictionary<string, decimal?> Measurements { get; init; } = [];
    // Relative weights are normalized by the server. Omit to use the profile.
    public Dictionary<string, decimal>? Weights { get; init; }
}

public record IndicatorRule(string Code, string Name, string Unit, string Direction,
    decimal Limit, decimal Target, decimal Weight, decimal InputMin, decimal InputMax);
public record FuelRule(string Code, string Name, string Note, IReadOnlyList<IndicatorRule> Indicators);
public record IndicatorAssessment(IndicatorRule Rule, decimal? Value, decimal Weight,
    decimal? Score, decimal? Contribution, string Status, decimal? Deviation);
public record AssessmentResponse(int? Id, DateTime? CreatedAtUtc, string FuelCode,
    string FuelName, string LotNumber, string? Supplier, string? Comment,
    string Status, decimal? Score, int MissingCount, int ViolationCount,
    IReadOnlyList<IndicatorAssessment> Indicators);
