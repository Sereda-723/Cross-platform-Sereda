using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Models;

public class QualityCheck
{
    public int Id { get; private set; }
    public int FuelGradeId { get; private set; }
    public FuelGrade FuelGrade { get; private set; } = null!;
    public int GasStationId { get; private set; }
    public GasStation GasStation { get; private set; } = null!;
    public DateTime CheckedAtUtc { get; private set; }
    public QualityCheckResult Result { get; private set; }
    [MaxLength(1000)]
    public string? Comment { get; private set; }

    public bool RecordResult(int fuelGradeId, int gasStationId,
        DateTimeOffset checkedAt, QualityCheckResult result, string? comment)
    {
        if (fuelGradeId <= 0 || gasStationId <= 0 || checkedAt == default ||
            checkedAt > DateTimeOffset.UtcNow || !Enum.IsDefined(result) ||
            comment?.Length > 1000 ||
            (result == QualityCheckResult.Failed && string.IsNullOrWhiteSpace(comment)))
            return false;

        FuelGradeId = fuelGradeId;
        GasStationId = gasStationId;
        CheckedAtUtc = checkedAt.UtcDateTime;
        Result = result;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        return true;
    }
}
