using System.Text.Json.Serialization;

namespace MailInfra.Sdk;

public sealed class SendEmailResponse
{
    [JsonPropertyName("data")]
    public SendEmailData Data { get; set; } = new();
}

public sealed class SendEmailData
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("skipped_recipients")]
    public IReadOnlyList<string> SkippedRecipients { get; set; } = Array.Empty<string>();
}
