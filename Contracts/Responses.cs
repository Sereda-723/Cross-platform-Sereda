using FuelQualitySereda.Models;

namespace FuelQualitySereda.Contracts;

public record QualityCheckResponse(
    int Id,
    int FuelGradeId,
    int GasStationId,
    DateTime CheckedAtUtc,
    QualityCheckResult Result,
    string? Comment);

public record CheckReportResponse(
    int Id,
    string Fuel,
    string Station,
    DateTime CheckedAtUtc,
    QualityCheckResult Result,
    string? Comment);

public record StationSummaryResponse(
    int Id,
    string Name,
    string City,
    int Total,
    int Passed,
    int Failed,
    int NotRecorded);