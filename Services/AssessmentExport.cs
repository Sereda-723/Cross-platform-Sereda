using System.Globalization;
using System.Text;
using System.Xml.Linq;
using FuelQualitySereda.Contracts;

namespace FuelQualitySereda.Services;

public static class AssessmentExport
{
    private static string Number(decimal? value) => value?.ToString("0.############", CultureInfo.InvariantCulture) ?? "";
    public static byte[] Xml(AssessmentResponse item)
    {
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("FuelCheck", new XAttribute("version", "1"),
                new XElement("RuleVersion", "coursework-v1"), new XElement("FuelCode", item.FuelCode),
                new XElement("Id", item.Id), new XElement("CreatedAtUtc", item.CreatedAtUtc),
                new XElement("Fuel", item.FuelName), new XElement("LotNumber", item.LotNumber),
                new XElement("Supplier", item.Supplier), new XElement("Comment", item.Comment),
                new XElement("Status", item.Status), new XElement("Score", Number(item.Score)),
                new XElement("Indicators", item.Indicators.Select(i => new XElement("Indicator",
                    new XAttribute("code", i.Rule.Code), new XElement("Name", i.Rule.Name),
                    new XElement("Unit", i.Rule.Unit), new XElement("Value", Number(i.Value)),
                    new XElement("Direction", i.Rule.Direction), new XElement("Limit", Number(i.Rule.Limit)),
                    new XElement("Target", Number(i.Rule.Target)), new XElement("Weight", Number(i.Weight)),
                    new XElement("Score", Number(i.Score)), new XElement("Contribution", Number(i.Contribution)),
                    new XElement("Status", i.Status), new XElement("Deviation", Number(i.Deviation)))))));
        using var stream = new MemoryStream();
        doc.Save(stream);
        return stream.ToArray();
    }

    public static byte[] Csv(AssessmentResponse item)
    {
        static string N(decimal? value) => Number(value).Replace('.', ',');
        static string Status(string value) => value switch
        {
            "Passed" => "В пределах допуска", "Failed" => "Есть нарушения",
            "Missing" => "Нет измерения", "Incomplete" => "Недостаточно данных", _ => value
        };
        // Quoting alone does not prevent spreadsheet formulas from executing.
        static string Cell(string? value)
        {
            var s = value ?? "";
            if (s.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n') s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
        var lines = new List<string>
        {
            "Партия;Топливо;Поставщик;Итоговый статус;Общий балл;Показатель;Единица;Значение;Условие;Предел;Цель;Вес;Балл;Вклад;Статус;Отклонение"
        };
        foreach (var i in item.Indicators)
            lines.Add(string.Join(';', Cell(item.LotNumber), Cell(item.FuelName), Cell(item.Supplier), Cell(Status(item.Status)),
                N(item.Score), Cell(i.Rule.Name), Cell(i.Rule.Unit), N(i.Value), Cell(i.Rule.Direction == "min" ? "≥" : "≤"), N(i.Rule.Limit),
                N(i.Rule.Target), N(i.Weight), N(i.Score), N(i.Contribution), Cell(Status(i.Status)), N(i.Deviation)));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", lines))).ToArray();
    }
}
