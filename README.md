# MailInfra .NET SDK (minimal)

Minimal .NET client for the [MailInfra](https://mailinfra.ru/) transactional email API.

> Unofficial sample/SDK draft. Not affiliated with MailInfra.

## Why

MailInfra has official SDKs for Python/TS/PHP/Go, but no .NET SDK. This repo shows a small, idiomatic .NET client with the important production details:

- `Authorization: Bearer <key>` auth
- `Idempotency-Key` support (safe retries)
- basic retries for `429` / `5xx`
- typed request/response models
- xUnit tests

## Install / use

```bash
dotnet add package MailInfra.Sdk # when/if published
```

Local use: reference `src/MailInfra.Sdk/MailInfra.Sdk.csproj`.

## Quick start

```csharp
using MailInfra.Sdk;

var client = new MailInfraClient(new MailInfraOptions
{
    ApiKey = Environment.GetEnvironmentVariable("MAILINFRA_API_KEY")! // mi_test_... or mi_live_...
});

var result = await client.SendEmailAsync(new SendEmailRequest
{
    From = "hello@your-domain.ru",
    To = ["user@example.com"],
    Subject = "Welcome",
    Html = "<p>Hello!</p>",
    Text = "Hello!"
}, idempotencyKey: "welcome-user-42");

Console.WriteLine($"{result.Id} {result.Status}"); // SIMULATED (test) or QUEUED (live)
```

## Notes

- `mi_test_...` = sandbox (no real delivery, returns `SIMULATED`).
- `mi_live_...` = production; requires a verified sending domain.
- MailInfra currently accepts exactly 1 `to` recipient per request (send one request per recipient).
- For real projects, send via `IHttpClientFactory` and add your logging/observability.

## Docs

- https://docs.mailinfra.ru/intro
- https://docs.mailinfra.ru/sending/single-email
- https://docs.mailinfra.ru/webhooks/overview
