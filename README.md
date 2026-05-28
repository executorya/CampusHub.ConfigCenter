# CampusHub.ConfigCenter

Учебный проект на ASP.NET Core Minimal API для демонстрации системы конфигурации ASP.NET Core.

Проект показывает, как приложение читает настройки из разных источников, как работает порядок провайдеров конфигурации и как привязывать секции конфигурации к strongly typed options.

## Что реализовано

- Подключение конфигурации из `appsettings.json`.
- Подключение конфигурации из `appsettings.Development.json`.
- Подключение XML-файла `portal.xml`.
- Подключение INI-файла `notifications.ini`.
- Собственный текстовый configuration provider для `customsettings.txt`.
- Подключение in-memory settings.
- Подключение environment variables.
- Подключение command line arguments.
- Использование `IConfiguration`, `IConfigurationSection`, `Bind`, `IOptions<T>`.
- Middleware `PortalHeaderMiddleware`, который использует настройки портала.

## Запуск

```powershell
dotnet run
```

По умолчанию проект запускается на:

```text
http://localhost:5141
```

В `Properties/launchSettings.json` уже настроены переменная окружения и аргументы командной строки:

```text
Portal__SupportEmail=support-env@campushub.local
--Portal:Title=CampusHub-CLI --FeatureFlags:ExamMode=true
```

## Основные маршруты

| Маршрут | Назначение |
|---|---|
| `/` | Главная HTML-страница со ссылками |
| `/config/raw` | Чтение отдельных значений через `IConfiguration` |
| `/config/section/portal` | Получение секции `Portal` и ее дочерних элементов |
| `/config/tree` | Дерево настроек выбранной секции |
| `/config/tree?section=Notifications` | Дерево секции `Notifications` |
| `/config/connection` | Чтение connection string |
| `/config/providers` | Список подключенных configuration providers |
| `/config/custom` | Значения из собственного текстового provider |
| `/config/bind` | Привязка секции `Portal` к объекту `PortalOptions` |
| `/config/options` | Чтение настроек через `IOptions<T>` |
| `/config/effective` | Итоговые значения и объяснение, какой источник победил |

## Структура проекта

```text
CampusHub.ConfigCenter/
├─ Program.cs
├─ Configuration/
│  ├─ TextConfigurationExtensions.cs
│  ├─ TextConfigurationProvider.cs
│  └─ TextConfigurationSource.cs
├─ Middleware/
│  └─ PortalHeaderMiddleware.cs
├─ Models/
│  ├─ AdminOptions.cs
│  ├─ NotificationOptions.cs
│  └─ PortalOptions.cs
├─ appsettings.json
├─ appsettings.Development.json
├─ portal.xml
├─ notifications.ini
└─ customsettings.txt
```

## Примеры проверки

```powershell
curl http://localhost:5141/config/raw
curl http://localhost:5141/config/providers
curl http://localhost:5141/config/effective
```
