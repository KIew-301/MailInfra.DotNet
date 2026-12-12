namespace MailInfra.Sdk;

public sealed class MailInfraOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public Uri BaseUri { get; set; } = new("https://app.mailinfra.ru");
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
}
