using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Models;

public class FuelGrade
{
    public int Id { get; private set; }
    [MaxLength(100)]
    public string Name { get; private set; } = string.Empty;
    [MaxLength(30)]
    public string FuelType { get; private set; } = string.Empty;
    [MaxLength(1000)]
    public string? Description { get; private set; }

    public bool UpdateDetails(string name, string fuelType, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 ||
            fuelType is not ("Бензин" or "Дизельное топливо" or "Сжиженный газ" or "Сжатый природный газ") ||
            description?.Length > 1000)
            return false;

        Name = name.Trim();
        FuelType = fuelType;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        return true;
    }
}
