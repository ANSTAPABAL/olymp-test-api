1.25

# Модуль кастомных dashboard, chart и CRM-интеграций для сервиса "Олимп"

## 1. Назначение

Этот файл описывает, какие файлы добавлены, как работает небольшая БД, как
получать dashboard и chart-данные, как логировать события, как мониторить
модули и как отправлять уведомления пользователю по `userId`.

Решение сделано как стартовый backend-модуль на ASP.NET Core 8 + SQLite:

- данные не хардкодятся в endpoints;
- при первом запуске создается файл БД `OlympDashboard.Api/App_Data/olymp-dashboard.db`;
- сидер генерирует случайных пользователей и индивидуальные чарты;
- у каждого пользователя есть от 1 до 3 графиков;
- у каждого графика есть точки за 14 дней;
- уведомления сохраняются в БД и логируются;
- события модулей сохраняются в telemetry-таблицу и логируются;
- CRM подключается через универсальный интерфейс `ICrmDashboardModule`.

## 2. Структура файлов

```text
OlympDashboard.Api/
  Program.cs
  appsettings.json
  Data/
    OlympDashboardDbContext.cs
    DashboardSeeder.cs
  Domain/
    DashboardEntities.cs
  Endpoints/
    DashboardEndpoints.cs
  Integrations/
    CrmDashboardModule.cs
  Services/
    DashboardServices.cs
docs/
  OLYMP_DASHBOARD_MODULE.md
README.md
```

## 3. Что делает каждый файл

### 3.1 `Program.cs`

Точка входа приложения.

Здесь подключаются:

- Swagger;
- SQLite через EF Core;
- `DashboardSeeder`;
- query service для dashboard;
- notification service;
- telemetry service;
- CRM-модули через `ICrmDashboardModule`.

Важный блок:

```csharp
builder.Services.AddDbContext<OlympDashboardDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("OlympDashboard")));

builder.Services.AddScoped<DashboardSeeder>();
builder.Services.AddScoped<IDashboardQueryService, DashboardQueryService>();
builder.Services.AddScoped<IDashboardNotificationService, DashboardNotificationService>();
builder.Services.AddScoped<IModuleTelemetryService, ModuleTelemetryService>();
builder.Services.AddScoped<ICrmDashboardModule, DemoCrmDashboardModule>();
```

Если появляется новый CRM-модуль, его нужно зарегистрировать так:

```csharp
builder.Services.AddScoped<ICrmDashboardModule, BitrixDashboardModule>();
builder.Services.AddScoped<ICrmDashboardModule, AmoCrmDashboardModule>();
```

### 3.2 `appsettings.json`

Хранит строку подключения:

```json
{
  "ConnectionStrings": {
    "OlympDashboard": "Data Source=App_Data/olymp-dashboard.db"
  }
}
```

Для production лучше вынести строку подключения в переменные окружения или
секреты окружения:

```powershell
$env:ConnectionStrings__OlympDashboard="Data Source=/data/olymp-dashboard.db"
```

### 3.3 `Domain/DashboardEntities.cs`

Содержит основные таблицы:

- `DashboardUser` - пользователь dashboard;
- `ChartDefinition` - описание графика;
- `ChartPoint` - точки графика;
- `NotificationMessage` - отправленные уведомления;
- `ModuleTelemetryEvent` - события мониторинга.

Блок расширения:

```csharp
public sealed class ModuleTelemetryEvent
{
    public Guid Id { get; set; }
    public string ModuleKey { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
}
```

Сюда можно добавлять поля:

- `TenantId`, если один сервис обслуживает много клиентов;
- `CrmAccountId`, если нужно связать событие с внешней CRM;
- `TraceId`, если подключен OpenTelemetry;
- `DurationMs`, если нужно мониторить скорость операций.

### 3.4 `Data/OlympDashboardDbContext.cs`

Описывает схему БД, индексы, связи и ограничения.

Главная идея:

- один пользователь имеет много чартов;
- один чарт имеет много точек;
- один пользователь имеет много уведомлений;
- telemetry пишется отдельно, чтобы не смешивать бизнес-данные и monitoring.

Для production стоит добавить миграции:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialDashboardSchema
dotnet ef database update
```

В текущем демо используется `EnsureCreatedAsync`, чтобы стартовать быстро без
ручного наката миграций.

### 3.5 `Data/DashboardSeeder.cs`

Создает тестовые данные без ручного хардкода каждой записи.

Что генерируется:

- 12 пользователей;
- случайные имена, роли и email;
- 1-3 графика на пользователя;
- 14 точек данных на каждый график;
- разные метрики: `deals`, `revenue`, `conversion`, `tickets`.

Важный момент:

```csharp
var random = new Random(125);
```

Seed фиксированный. Это значит, что данные выглядят случайными, но повторяемы.
Так удобнее тестировать и сравнивать результаты.

Если нужны полностью новые значения при каждом пересоздании БД:

```csharp
var random = Random.Shared;
```

### 3.6 `Services/DashboardServices.cs`

Содержит три сервисных слоя.

`IDashboardQueryService` отвечает за чтение dashboard:

```csharp
Task<IReadOnlyList<UserDashboardDto>> GetDashboardsAsync(CancellationToken cancellationToken);
Task<UserDashboardDto?> GetDashboardByUserIdAsync(Guid userId, CancellationToken cancellationToken);
```

`IDashboardNotificationService` отвечает за уведомления:

```csharp
Task<NotificationDto> SendAsync(Guid userId, SendNotificationRequest request, CancellationToken cancellationToken);
```

`IModuleTelemetryService` отвечает за мониторинг:

```csharp
Task TrackAsync(string moduleKey, string eventName, string severity, object payload, CancellationToken cancellationToken);
```

Большой блок, куда подключать реальные уведомления:

```csharp
// In production this is the place for Telegram, email, push, SMS, CRM task, or webhook.
logger.LogInformation(
    "Notification {NotificationId} sent to user {UserId} by {Channel}",
    notification.Id,
    userId,
    notification.Channel);
```

Что добавить дальше:

- `ITelegramSender`;
- `IEmailSender`;
- `ISmsSender`;
- `IWebhookSender`;
- routing по `request.Channel`;
- retry policy;
- outbox-таблицу для гарантированной доставки.

### 3.7 `Endpoints/DashboardEndpoints.cs`

Описывает API.

Endpoints:

```text
GET  /api/dashboard/users
GET  /api/dashboard/users/{userId}
POST /api/dashboard/users/{userId}/notifications
POST /api/dashboard/modules/{moduleKey}/events
POST /api/dashboard/crm/sync
GET  /api/dashboard/telemetry
```

Пример отправки уведомления:

```http
POST /api/dashboard/users/00000000-0000-0000-0000-000000000000/notifications
Content-Type: application/json

{
  "channel": "telegram",
  "subject": "Просадка конверсии",
  "body": "У пользователя упала конверсия ниже 10%."
}
```

Пример записи события мониторинга:

```http
POST /api/dashboard/modules/crm-sales/events
Content-Type: application/json

{
  "eventName": "chart.rendered",
  "severity": "info",
  "payload": {
    "chartId": "sales-14d",
    "durationMs": 42
  }
}
```

### 3.8 `Integrations/CrmDashboardModule.cs`

Универсальный контракт для любых CRM:

```csharp
public interface ICrmDashboardModule
{
    string ModuleKey { get; }
    Task SyncAsync(IModuleTelemetryService telemetry, CancellationToken cancellationToken);
}
```

Как подключить новую CRM:

```csharp
public sealed class BitrixDashboardModule : ICrmDashboardModule
{
    public string ModuleKey => "bitrix24";

    public async Task SyncAsync(IModuleTelemetryService telemetry, CancellationToken cancellationToken)
    {
        // 1. Получить сделки из Bitrix24.
        // 2. Привести поля к общей модели Olymp.
        // 3. Сохранить chart данные.
        // 4. Записать telemetry событие.
        await telemetry.TrackAsync(
            ModuleKey,
            "bitrix.sync.completed",
            "info",
            new { importedDeals = 100 },
            cancellationToken);
    }
}
```

Регистрация:

```csharp
builder.Services.AddScoped<ICrmDashboardModule, BitrixDashboardModule>();
```

## 4. Как запустить

```powershell
cd OlympDashboard.Api
dotnet run
```

После запуска:

1. Открыть Swagger.
2. Вызвать `GET /api/dashboard/users`.
3. Скопировать `userId`.
4. Вызвать `GET /api/dashboard/users/{userId}`.
5. Отправить уведомление через `POST /api/dashboard/users/{userId}/notifications`.
6. Проверить события через `GET /api/dashboard/telemetry`.

## 5. Как это мониторить в коде

Минимальный встроенный мониторинг уже есть:

- все уведомления пишутся в таблицу `Notifications`;
- все module events пишутся в таблицу `TelemetryEvents`;
- все важные действия пишутся через `ILogger`;
- у telemetry-событий есть `CorrelationId`.

Пример:

```csharp
await telemetry.TrackAsync(
    "crm-sales",
    "deals.import.completed",
    "info",
    new { imported = 240, skipped = 3 },
    cancellationToken);
```

Что делать в production:

- подключить OpenTelemetry;
- экспортировать traces/metrics/logs в Grafana, Prometheus, Seq, ELK или Datadog;
- добавить health checks `/health`;
- добавить alert rules на ошибки и долгие операции;
- логировать `tenantId`, `userId`, `moduleKey`, `correlationId`.

## 6. Универсальная схема подключения модулей

Каждый модуль должен отвечать на 5 вопросов:

1. Какой `ModuleKey`?
2. Какие метрики он поставляет?
3. Как маппятся внешние пользователи CRM на `DashboardUser`?
4. Какие события мониторинга пишет модуль?
5. Какие уведомления может инициировать модуль?

Рекомендуемый интерфейс:

```csharp
public interface ICrmDashboardModule
{
    string ModuleKey { get; }
    Task SyncAsync(IModuleTelemetryService telemetry, CancellationToken cancellationToken);
}
```

Для более зрелой версии можно расширить:

```csharp
public interface IOlympModule
{
    string ModuleKey { get; }
    string DisplayName { get; }
    Task<ModuleHealth> CheckHealthAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ChartDefinition>> BuildChartsAsync(Guid userId, CancellationToken cancellationToken);
    Task SyncAsync(CancellationToken cancellationToken);
}
```

## 7. Что доработать дальше

Для реального production-релиза нужно:

- заменить `EnsureCreatedAsync` на EF migrations;
- добавить авторизацию;
- добавить tenant isolation, если сервис мультиклиентский;
- заменить демо-уведомления на реальные providers;
- добавить outbox для надежной отправки уведомлений;
- добавить frontend страницу charts;
- добавить OpenTelemetry;
- добавить docker-compose с API + БД + monitoring;
- добавить тесты на endpoints, seed и CRM adapters.

## 8. Пример frontend-подключения

Любой frontend может брать данные так:

```typescript
const response = await fetch("/api/dashboard/users");
const dashboards = await response.json();
```

Ожидаемый формат:

```json
[
  {
    "userId": "guid",
    "fullName": "Aleksey Volkov",
    "email": "aleksey.volkov.1@olymp.local",
    "role": "Analyst",
    "charts": [
      {
        "chartId": "guid",
        "moduleKey": "olymp-core",
        "title": "Aleksey Volkov: revenue",
        "chartType": "line",
        "metricKey": "revenue",
        "points": [
          {
            "date": "2026-04-15",
            "value": 120000,
            "label": "D1"
          }
        ]
      }
    ]
  }
]
```

## 9. Итог

Текущий модуль уже можно запускать и использовать как основу:

- база создается автоматически;
- данные генерируются сидером;
- пользователи и чарты доступны через API;
- уведомления отправляются по `userId`;
- monitoring events пишутся в БД;
- CRM-модули подключаются без переписывания endpoints.
