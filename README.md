# Контроль качества топлива: Web API + Angular

ASP.NET Core Web API, .NET 9, EF Core 9, SQL Server LocalDB.
Тема: марки топлива, АЗС и проверки качества. Результат проверки вводит пользователь.

## Ветки и клиентская лабораторная

- `main` сохраняет серверную часть без Angular.
- `feature/lab2-angular-client` содержит сервер и клиент в папке `client`.

Можно сначала изучить сервер в `main`, затем переключиться на клиентскую ветку:

```powershell
git fetch origin
git switch --track origin/feature/lab2-angular-client
```

Если локальная ветка уже создана: `git switch feature/lab2-angular-client`, затем `git pull --ff-only`.

Запуск Angular в отдельном терминале:

```powershell
cd client
npm ci
npm start
```

Адрес интерфейса: http://localhost:4200. Нужен Node.js 24 LTS (24.15+).
Параллельно запустите API командой ниже. Логины: `admin` и `guest`.
Перед первым входом задайте собственный пароль администратора из корня проекта:

```powershell
dotnet user-secrets set "DemoAccounts:admin" "ВАШ_ПАРОЛЬ" --project FuelQualitySereda.csproj
```

Пароль хранится локально вне репозитория и проверяется сервером через `POST /api/auth/login`.
Для входа кнопкой «Войти как гость» пароль не требуется. При необходимости так же задайте `DemoAccounts:guest` для гостевой формы входа.
Все существующие маршруты API и Postman сохранены. Подробности, структура файлов, проверка и общая сборка: [client/README.md](client/README.md).

## Запуск из исходников (Windows)

Установите .NET 9 SDK и SQL Server Express LocalDB (компонент Visual Studio).
В каталоге репозитория выполните:

```powershell
dotnet run --project FuelQualitySereda.csproj --launch-profile http
```

Сервер: `http://localhost:5139`. При отдельном запуске API корневой адрес возвращает 404. После сборки клиента в `wwwroot` сервер также раздаёт интерфейс.
Проверка работы: `GET http://localhost:5139/api/fuel-grades`.
Клиентская ветка использует отдельную базу `FuelQualitySeredaAngular`, создаваемую миграциями при запуске.
База первой работы `FuelQualitySereda` не изменяется. В новой пустой базе создаются 10 марок топлива, 8 вымышленных АЗС и 24 учебные проверки. Одна АЗС остаётся без проверок.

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

Марка топлива: `name`, `fuelType` ("Бензин", "Дизельное топливо", "Сжиженный газ", "Сжатый природный газ"), `description`.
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
создаёт дополнительную запись, перезапускает сервер и проверяет её сохранение,
затем удаляет эту запись с новым токеном.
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
