using System.ComponentModel.DataAnnotations;
using FuelQualitySereda.Models;

namespace FuelQualitySereda.Contracts;

public sealed class LoginRequest
{
    [Required, StringLength(100)]
    public string Username { get; init; } = string.Empty;
    [Required, StringLength(200)]
    public string Password { get; init; } = string.Empty;
}

public sealed class FuelGradeRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;
    [Required, RegularExpression("^(Бензин|Дизельное топливо|Сжиженный газ|Сжатый природный газ)$")]
    public string FuelType { get; init; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; init; }
}

public sealed class GasStationRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;
    [Required, StringLength(100)]
    public string City { get; init; } = string.Empty;
    [Required, StringLength(200)]
    public string Address { get; init; } = string.Empty;
    [Required, StringLength(100)]
    public string Organization { get; init; } = string.Empty;
}

public sealed class QualityCheckRequest
{
    [Range(1, int.MaxValue)]
    public int FuelGradeId { get; init; }
    [Range(1, int.MaxValue)]
    public int GasStationId { get; init; }
    public DateTimeOffset CheckedAt { get; init; }
    public QualityCheckResult Result { get; init; }
    [StringLength(1000)]
    public string? Comment { get; init; }
}
