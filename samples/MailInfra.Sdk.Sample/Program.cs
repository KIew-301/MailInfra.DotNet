using MailInfra.Sdk;

var apiKey = Environment.GetEnvironmentVariable("MAILINFRA_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Задайте переменную окружения MAILINFRA_API_KEY (mi_test_... или mi_live_...).");
    return;
}

var from = Environment.GetEnvironmentVariable("MAILINFRA_FROM") ?? "hello@your-domain.ru";
var to = Environment.GetEnvironmentVariable("MAILINFRA_TO") ?? "user@example.com";

var client = new MailInfraClient(new MailInfraOptions { ApiKey = apiKey });

var result = await client.SendEmailAsync(new SendEmailRequest
{
    From = from,
    To = [to],
    Subject = "Тест MailInfra из .NET",
    Html = "<p>Привет из .NET!</p>",
    Text = "Привет из .NET!"
}, idempotencyKey: $"sample-{Guid.NewGuid():N}");

Console.WriteLine($"Отправлено: id={result.Id}, status={result.Status}");
