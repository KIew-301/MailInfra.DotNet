# MailInfra .NET SDK (минимальный пример)

Минимальный .NET-клиент для [MailInfra](https://mailinfra.ru/) — российского API транзакционных email (коды подтверждения, чеки, уведомления).

> Неофициальный пример/черновик SDK. Проект не связан с MailInfra.

## Что внутри

- `MailInfraClient` на `HttpClient` (`net8.0`)
- отправка письма `POST /v1/emails`
- заголовок `Authorization: Bearer <API-ключ>`
- поддержка `Idempotency-Key` (безопасные повторы)
- базовые ретраи при `429` и `5xx` (с учётом `Retry-After`)
- типизированные модели запроса/ответа и ошибка `MailInfraException`
- xUnit-тесты

## Быстрый старт

```csharp
using MailInfra.Sdk;

var client = new MailInfraClient(new MailInfraOptions
{
    ApiKey = Environment.GetEnvironmentVariable("MAILINFRA_API_KEY")! // mi_test_... или mi_live_...
});

var result = await client.SendEmailAsync(new SendEmailRequest
{
    From = "hello@your-domain.ru",
    To = ["user@example.com"],
    Subject = "Привет от MailInfra",
    Html = "<p>Письмо отправлено из .NET</p>",
    Text = "Письмо отправлено из .NET"
}, idempotencyKey: "welcome-user-42");

Console.WriteLine($"{result.Id} {result.Status}"); // SIMULATED (test) или QUEUED (live)
```

## Запуск примера

```powershell
$env:MAILINFRA_API_KEY="mi_test_..."   # sandbox: без реальной доставки
$env:MAILINFRA_FROM="hello@your-domain.ru"
$env:MAILINFRA_TO="you@example.com"

dotnet run --project samples/MailInfra.Sdk.Sample
```

- `mi_test_...` — sandbox, письмо не уходит реально, статус `SIMULATED`.
- `mi_live_...` — боевой режим, нужен подтверждённый домен отправителя, статус `QUEUED`.

## Ограничения

Это минимальный пример для основного сценария отправки. Не реализованы: вложения/шаблоны/`cc`/`bcc`/`send_at`/`metadata`, вебхуки и проверка HMAC-подписи, операции доменов/шаблонов/подавлений, NuGet-пакет.

## Документация MailInfra

- https://mailinfra.ru/
- https://docs.mailinfra.ru/intro
- https://docs.mailinfra.ru/sending/single-email

## Разработка

```powershell
dotnet test
```