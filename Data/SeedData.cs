using FuelQualitySereda.Models;
using Microsoft.EntityFrameworkCore;

namespace FuelQualitySereda.Data;

public static class SeedData
{
    public static async Task InitializeAsync(FuelQualitySeredaContext db)
    {
        if (db.Database.IsRelational() && !await db.FuelGrades.AnyAsync() && !await db.GasStations.AnyAsync())
        {
            await InitializeDemoAsync(db);
            return;
        }

        if (!await db.FuelGrades.AnyAsync())
        {
            foreach (var name in new[] { "АИ-92", "АИ-95", "АИ-98", "ДТ" })
            {
                var fuel = new FuelGrade();
                fuel.UpdateDetails(name, name == "ДТ" ? "Дизельное топливо" : "Бензин", null);
                db.FuelGrades.Add(fuel);
            }
            await db.SaveChangesAsync();
        }

        if (await db.GasStations.AnyAsync()) return;

        var first = new GasStation();
        first.UpdateDetails("Учебная АЗС № 1", "Москва", "Учебная улица, 1", "Учебная сеть");
        var second = new GasStation();
        second.UpdateDetails("Учебная АЗС № 2", "Москва", "Учебная улица, 2", "Учебная сеть");
        db.GasStations.AddRange(first, second);
        await db.SaveChangesAsync();

        var fuelId = await db.FuelGrades.OrderBy(f => f.Id).Select(f => f.Id).FirstAsync();
        foreach (var result in Enum.GetValues<QualityCheckResult>())
        {
            var check = new QualityCheck();
            check.RecordResult(fuelId, first.Id, DateTimeOffset.UtcNow.AddDays(-1), result,
                result == QualityCheckResult.Failed ? "Учебный пример несоответствия." : null);
            db.QualityChecks.Add(check);
        }
        await db.SaveChangesAsync();
    }

    private static async Task InitializeDemoAsync(FuelQualitySeredaContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var fuelData = new (string Name, string Type, string Description)[]
        {
            ("АИ-92", "Бензин", "Бензин с октановым числом 92."),
            ("АИ-95", "Бензин", "Бензин с октановым числом 95."),
            ("АИ-98", "Бензин", "Высокооктановый бензин с октановым числом 98."),
            ("АИ-100", "Бензин", "Высокооктановый бензин с октановым числом 100."),
            ("ДТ летнее", "Дизельное топливо", "Для эксплуатации в тёплый сезон."),
            ("ДТ зимнее", "Дизельное топливо", "Для эксплуатации при низких температурах."),
            ("ДТ арктическое", "Дизельное топливо", "Для эксплуатации в условиях сильного холода."),
            ("ДТ межсезонное", "Дизельное топливо", "Для переходных сезонов."),
            ("СУГ (пропан-бутан)", "Сжиженный газ", "Сжиженный углеводородный газ для газобаллонных автомобилей."),
            ("КПГ (метан)", "Сжатый природный газ", "Компримированный природный газ для газомоторного транспорта.")
        };
        var fuels = new List<FuelGrade>();
        foreach (var data in fuelData)
        {
            var fuel = new FuelGrade();
            if (!fuel.UpdateDetails(data.Name, data.Type, data.Description))
                throw new InvalidOperationException("Некорректная марка топлива.");
            fuels.Add(fuel);
        }
        db.FuelGrades.AddRange(fuels);

        // Вымышленные станции и результаты: демонстрационные данные, не реальные проверки.
        var stationData = new (string Name, string City, string Address, string Organization)[]
        {
            ("АЗС Северная", "Москва", "Северный проезд, 12", "Учебная сеть"),
            ("АЗС Центральная", "Тула", "Центральная улица, 24", "Учебная сеть"),
            ("АЗС Волга", "Казань", "Приволжский проезд, 8", "Учебная сеть"),
            ("АЗС Трасса", "Воронеж", "Дорожная улица, 15", "Учебная сеть"),
            ("АЗС Полярная", "Мурманск", "Полярный проезд, 6", "Учебная сеть"),
            ("АГЗС Восточная", "Самара", "Восточный проезд, 19", "Учебная сеть"),
            ("АГНКС Южная", "Ростов-на-Дону", "Южная улица, 10", "Учебная сеть"),
            ("АЗС Резервная", "Рязань", "Резервный проезд, 4", "Учебная сеть")
        };
        var stations = new List<GasStation>();
        foreach (var data in stationData)
        {
            var station = new GasStation();
            if (!station.UpdateDetails(data.Name, data.City, data.Address, data.Organization))
                throw new InvalidOperationException("Некорректная АЗС.");
            stations.Add(station);
        }
        db.GasStations.AddRange(stations);
        await db.SaveChangesAsync();

        const QualityCheckResult P = QualityCheckResult.Passed;
        const QualityCheckResult F = QualityCheckResult.Failed;
        const QualityCheckResult N = QualityCheckResult.NotRecorded;
        var samples = new (int Station, int Fuel, QualityCheckResult Result, string? Comment)[]
        {
            (0, 0, P, "Октановое число соответствует заявленной марке."),
            (0, 1, P, "Контрольная проба без видимых примесей."),
            (0, 2, F, "Октановое число ниже заявленного."),
            (0, 1, P, "Повторная проба соответствует требованиям."),
            (1, 0, P, "Показатели контрольной пробы в норме."),
            (1, 1, N, "Проба передана в лабораторию."),
            (1, 4, F, "Обнаружена вода в пробе."),
            (1, 4, P, "Повторный анализ после обслуживания резервуара."),
            (2, 1, P, "Октановое число соответствует заявленной марке."),
            (2, 3, P, "Контрольная проба соответствует требованиям."),
            (2, 7, N, "Ожидается результат лаборатории."),
            (3, 0, P, "Показатели контрольной пробы в норме."),
            (3, 4, P, "Вода и механические примеси не обнаружены."),
            (3, 5, F, "Температура предельной фильтруемости не соответствует заявленному классу."),
            (3, 5, P, "Повторная проба соответствует требованиям."),
            (4, 5, P, "Низкотемпературные свойства соответствуют классу."),
            (4, 6, P, "Проверка арктического топлива завершена."),
            (4, 6, N, "Ожидается заключение лаборатории."),
            (5, 8, P, "Состав газовой смеси соответствует требованиям."),
            (5, 8, F, "Обнаружено отклонение состава газовой смеси."),
            (5, 8, P, "Повторный контроль состава выполнен."),
            (6, 9, P, "Состав природного газа соответствует требованиям."),
            (6, 9, N, "Проба направлена на анализ."),
            (6, 9, P, "Повторный контроль без замечаний.")
        };
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < samples.Length; i++)
        {
            var sample = samples[i];
            var check = new QualityCheck();
            if (!check.RecordResult(fuels[sample.Fuel].Id, stations[sample.Station].Id,
                now.AddDays(i - samples.Length).AddHours(-2), sample.Result, sample.Comment))
                throw new InvalidOperationException("Некорректная проверка.");
            db.QualityChecks.Add(check);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
