# Olymp Dashboard

Стартовый модуль для сервиса "Олимп": кастомные dashboard-страницы, chart API,
SQLite база с тестовыми пользователями, логирование, мониторинг событий и
универсальный контракт подключения CRM-модулей.

## Запуск

```powershell
cd OlympDashboard.Api
dotnet run
```

Swagger откроется по адресу из консоли, обычно `https://localhost:7xxx/swagger`.

## Основные endpoints

- `GET /api/dashboard/users` - все пользователи с их чартами.
- `GET /api/dashboard/users/{userId}` - dashboard конкретного пользователя.
- `POST /api/dashboard/users/{userId}/notifications` - отправить уведомление по id.
- `POST /api/dashboard/modules/{moduleKey}/events` - записать событие мониторинга.
- `POST /api/dashboard/crm/sync` - запустить подключенные CRM-адаптеры.
- `GET /api/dashboard/telemetry` - последние события мониторинга.

Подробное ТЗ/инструкция: `docs/OLYMP_DASHBOARD_MODULE.md`.
