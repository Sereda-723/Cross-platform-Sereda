namespace FuelQualitySereda.Services;

public enum ServiceStatus
{
    Created,
    Success,
    NotFound,
    Invalid,
    Conflict
}

public record ServiceResult(
    ServiceStatus Status,
    int Id = 0,
    object? Data = null,
    string? Message = null);