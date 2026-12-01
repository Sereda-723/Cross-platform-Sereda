# FuelQualitySereda — лабораторная работа 2

ASP.NET Core Web API, .NET 9, EF Core 9, SQL Server LocalDB.
Тема: марки топлива, АЗС и проверки качества. Результат проверки вводит пользователь.

## Запуск из исходников (Windows)

Установите .NET 9 SDK и SQL Server Express LocalDB (компонент Visual Studio).
В каталоге репозитория выполните:

```powershell
dotnet run --project FuelQualitySereda.csproj --launch-profile http
```

Сервер: `http://localhost:5139`. Страниц интерфейса нет; корневой адрес возвращает 404.
Проверка работы: `GET http://localhost:5139/api/fuel-grades`.
База `FuelQualitySereda` создаётся миграциями при запуске. Миграция ЛР1 сохранена;
существующие марки топлива не удаляются. Начальные учебные данные добавляются
в пустые справочники. Вторая учебная АЗС намеренно не имеет проверок.

Для внешнего SQL Server задайте переменную
`ConnectionStrings__FuelQualitySeredaContext`. LocalDB работает на Windows;
для сервера на другой ОС нужен доступный SQL Server.

## Учебная авторизация

Как в примере преподавателя, `GET /api/auth/token` выдаёт токен роли `guest`,
`GET /api/auth/token/secret` — роли `admin`. Это локальная демонстрация механизма
ролей: пароль не запрашивается, административный токен доступен любому клиенту.
Токены действуют час. Ключ подписи генерируется при запуске и не хранится в Git;
после перезапуска получите новые токены. По умолчанию сервер слушает localhost.

В Postman используйте Authorization → Bearer Token. Заголовок запроса:
`Authorization: Bearer <token>`.
Чтение обычных записей открыто. Все отчёты требуют токен.
Создание, изменение и удаление разрешены только роли `admin`.
401 — нет действительного токена; 403 — роль не разрешает операцию.

## API

Для `/api/fuel-grades`, `/api/gas-stations`, `/api/quality-checks`:
GET списка, GET `/{id}`, POST, PUT `/{id}`, DELETE `/{id}`.
Создание возвращает 201 и Location, изменение/удаление — 204.
Неверные данные — 400, отсутствующая запись — 404,
удаление марки/АЗС с проверками — 409.

Марка топлива: `name`, `fuelType` ("Бензин" или "Дизельное топливо"), `description`.
АЗС: `name`, `city`, `address`, `organization`.
Проверка: `fuelGradeId`, `gasStationId`, `checkedAt`, `result`, `comment`.
Дата входа содержит часовой пояс, например `2026-01-01T12:00:00+03:00`;
в ответе `checkedAtUtc` содержит UTC. Значение без явно заданного смещения
интерпретируется стандартным JSON-десериализатором .NET; используйте Z или смещение.
Результаты: `NotRecorded`, `Passed`, `Failed`. Для Failed обязателен комментарий.
Будущая и отсутствующая дата недопустимы. Повторные проверки одной пары разрешены.
PUT заменяет редактируемые поля целиком; идентификатор передаётся только в URL.

Отчёты (LINQ Where/Select):

- `/api/reports/stations/{id}/checks` — проверки АЗС с названиями топлива и станции.
- `/api/reports/fuel-grades/{id}/checks` — история марки по АЗС.
- `/api/reports/failed-checks` — отрицательные результаты с названиями и причинами.
- `/api/reports/station-summary` — все АЗС и счётчики результатов, включая нулевые.

В классах используются UpdateDetails и RecordResult. Private set защищает поля
от обхода этих методов в прикладном коде. EF Core умеет работать с такими свойствами.
Три предметных класса не включают DTO, перечисление, контекст и настройки авторизации.

## Postman и проверка

Импортируйте `postman/FuelQuality.postman_collection.json` и запускайте коллекцию
целиком сверху вниз. Она получает токены, создаёт свои записи, сохраняет ID в переменные,
проверяет ответы и удаляет созданные данные в конце. При досрочном прерывании
тестовые записи могут остаться; следующий запуск создаст собственные.
Bruno не требуется.

Коллекция генерируется командой `python scripts/create_postman.py`.
Для автоматического прогона нужен Node.js с npm; Newman загружается через npx.

```powershell
dotnet publish FuelQualitySereda.csproj -c Release -p:UseAppHost=false -o artifacts/publish
python scripts/verify_release.py
```

Проверка запускает опубликованный DLL, выполняет 51 запрос Postman,
перезапускает сервер и сравнивает содержимое справочника до/после перезапуска.
Лог: `artifacts/api.log`. Сборка не включает сервер SQL и готовую базу данных.

## Готовая сборка и GitHub Release

Workflow `.github/workflows/release.yml` проверяет опубликованный проект на Windows
с реальным SQL Server LocalDB и только после успеха публикует архив в GitHub Releases.
Также сохраняется тег `lab1-mvc` на первой лабораторной.
Папка artifacts не хранится в Git. Каждый релиз привязан к проверенному коммиту.

Распакуйте архив релиза. Установите .NET 9 ASP.NET Core Runtime и SQL Server LocalDB.
В папке `app` выполните:

```powershell
dotnet FuelQualitySereda.dll
```

Коллекция находится в папке `postman`. Исходники можно открыть через
`FuelQualitySereda.sln`. Лабораторная 1: коммит `2be6457` / тег `lab1-mvc`.
