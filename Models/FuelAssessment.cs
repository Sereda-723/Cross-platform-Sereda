using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Models;

public class FuelAssessment
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    [MaxLength(30)] public string RuleVersion { get; set; } = "coursework-v1";
    public string RequestJson { get; set; } = "";
}
