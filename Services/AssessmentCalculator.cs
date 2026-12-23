using FuelQualitySereda.Contracts;

namespace FuelQualitySereda.Services;

// The coursework model: a limit maps to 0 and a target maps to 10.
// Compliance is independent of the weighted score, including zero-weight rows.
public class AssessmentCalculator
{
    public static readonly IReadOnlyList<FuelRule> Rules = Array.AsReadOnly(new[]
    {
        new FuelRule("ai95", "АИ-95-К5", "Параметры расчёта из курсовой. Цели и веса используются для сравнения партий.",
            Array.AsReadOnly(new[] {
                new IndicatorRule("RON", "Октановое число (ОЧИ)", "ед.", "min", 95, 97, 25, 0, 150),
                new IndicatorRule("MON", "Октановое число (ОЧМ)", "ед.", "min", 85, 87, 15, 0, 150),
                new IndicatorRule("S", "Содержание серы", "мг/кг", "max", 10, 1, 20, 0, 100000),
                new IndicatorRule("BENZENE", "Объёмная доля бензола", "% об.", "max", 1, 0.2m, 15, 0, 100),
                new IndicatorRule("RESIN", "Содержание смол", "мг/100 см³", "max", 5, 1, 10, 0, 10000),
                new IndicatorRule("INDUCTION", "Индукционный период", "мин", "min", 360, 600, 15, 0, 100000)
            })),
        new FuelRule("diesel-winter", "ДТ-З-К5", "Учебный профиль зимнего дизеля с пределом фильтруемости −20 °C. Пределы зависят от класса топлива; цели и веса заданы для примера.",
            Array.AsReadOnly(new[] {
                new IndicatorRule("CN", "Цетановое число", "ед.", "min", 51, 55, 25, 0, 150),
                new IndicatorRule("FLASH", "Температура вспышки", "°C", "min", 55, 70, 15, -100, 300),
                new IndicatorRule("S", "Содержание серы", "мг/кг", "max", 10, 1, 20, 0, 100000),
                new IndicatorRule("WATER", "Содержание воды", "мг/кг", "max", 200, 50, 15, 0, 100000),
                new IndicatorRule("WEAR", "Диаметр пятна износа", "мкм", "max", 460, 300, 10, 0, 10000),
                new IndicatorRule("CFPP", "Температура фильтруемости", "°C", "max", -20, -32, 15, -100, 100)
            }))
    });

    public AssessmentResponse Calculate(AssessmentRequest request)
    {
        var profile = Rules.FirstOrDefault(r => r.Code == request.FuelCode)
            ?? throw new ArgumentException("Выберите поддерживаемую марку топлива.");
        if (string.IsNullOrWhiteSpace(request.LotNumber) || request.LotNumber.Trim().Length > 100 ||
            request.Supplier?.Length > 200 || request.Comment?.Length > 1000)
            throw new ArgumentException("Укажите номер партии и проверьте длину текстовых полей.");
        if (request.Measurements is null || request.Measurements.Keys.Except(profile.Indicators.Select(i => i.Code)).Any())
            throw new ArgumentException("Переданы неизвестные показатели.");
        var weights = request.Weights ?? profile.Indicators.ToDictionary(r => r.Code, r => r.Weight);
        if (weights.Count != profile.Indicators.Count ||
            profile.Indicators.Any(r => !weights.TryGetValue(r.Code, out var w) || w < 0 || w > 100) ||
            weights.Values.Sum() <= 0)
            throw new ArgumentException("Задайте веса всех шести показателей от 0 до 100. Сумма должна быть больше нуля.");
        var totalWeight = weights.Values.Sum();
        var rows = profile.Indicators.Select(rule =>
        {
            request.Measurements.TryGetValue(rule.Code, out var value);
            if (value.HasValue && (value < rule.InputMin || value > rule.InputMax))
                throw new ArgumentException($"{rule.Name}: допустимый диапазон ввода {rule.InputMin}…{rule.InputMax} {rule.Unit}.");
            var weight = weights[rule.Code] / totalWeight;
            var violation = value.HasValue && (rule.Direction == "min" ? value < rule.Limit : value > rule.Limit);
            decimal? score = value.HasValue
                ? Math.Clamp(10m * (value.Value - rule.Limit) / (rule.Target - rule.Limit), 0m, 10m) : null;
            return new IndicatorAssessment(rule, value, weight, score, score * weight,
                value is null ? "Missing" : violation ? "Failed" : "Passed",
                violation ? Math.Abs(value!.Value - rule.Limit) : null);
        }).ToList();
        var missing = rows.Count(r => r.Status == "Missing");
        var violations = rows.Count(r => r.Status == "Failed");
        return new(null, null, profile.Code, profile.Name, request.LotNumber.Trim(),
            request.Supplier?.Trim(), request.Comment?.Trim(),
            violations > 0 ? "Failed" : missing > 0 ? "Incomplete" : "Passed",
            missing > 0 ? null : rows.Sum(r => r.Contribution), missing, violations, rows);
    }
}
