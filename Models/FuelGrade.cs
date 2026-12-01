using System.ComponentModel.DataAnnotations;

namespace FuelQualitySereda.Models;

public class FuelGrade
{
    public int Id { get; set; }

    [Display(Name = "Марка топлива")]
    [Required(ErrorMessage = "Укажите название марки топлива.")]
    [StringLength(100, ErrorMessage = "Название не должно превышать 100 символов.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Вид топлива")]
    [Required(ErrorMessage = "Выберите вид топлива.")]
    [StringLength(30)]
    [RegularExpression("^(Бензин|Дизельное топливо)$", ErrorMessage = "Выберите бензин или дизельное топливо.")]
    public string FuelType { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [StringLength(1000, ErrorMessage = "Описание не должно превышать 1000 символов.")]
    public string? Description { get; set; }
}
