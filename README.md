# Usedesk Checker

Фоновое Windows-приложение для мониторинга тикетов Usedesk. Каждые 60 секунд проверяет API (`https://api.usedesk.ru/tickets`) на наличие тикетов в статусах **«Новый»** и **«Открыт»**, назначенных на указанного сотрудника, а затем показывает всплывающее уведомление в правом нижнем углу экрана.

## Возможности

- Всплывающее уведомление со списком тикетов (ID и тема); клик по тикету открывает его в браузере
- Уведомление висит на экране, пока есть открытые тикеты, обновляется при изменении списка и закрывается само, когда тикетов не осталось
- Иконка в трее: настройки и выход
- Настройка AgentId и API-токена через GUI — сохраняются в `config.json` рядом с .exe (при первом запуске без конфига окно настроек открывается автоматически)
- Префикс `[Ticket#…]` автоматически убирается из темы тикета, чтобы номер не дублировался

## Сборка .exe

Запустите `publish.bat` или выполните:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibsForSelfExtract=true -p:DebuggerSupport=false -p:MetadataUpdaterSupport=false -p:UseSystemResourceKeys=true -o publish
```

Готовый автономный .exe (не требует установленного .NET) — в папке `publish`.

## Структура проекта

| Файл | Описание |
|------|----------|
| `Program.cs` | Основная логика: опрос API, трей, работа с конфигом |
| `NotificationForm.cs` | Всплывающее уведомление |
| `SettingsForm.cs` | Диалог настроек (AgentId, API-токен) |
| `AppJsonContext.cs` | Source generator для безопасной JSON-сериализации |
| `config.example.json` | Шаблон конфигурации |
| `publish.bat` | Скрипт сборки .exe |
| `UsedeskChecker.csproj` | Проект .NET 8.0 (WinForms) |