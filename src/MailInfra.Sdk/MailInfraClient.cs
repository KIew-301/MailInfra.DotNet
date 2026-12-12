using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MailInfra.Sdk;

public sealed class MailInfraClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;

    public MailInfraClient(MailInfraOptions options)
        : this(CreateHttpClient(options), ownsHttpClient: true)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("ApiKey is required.", nameof(options));
    }

    public MailInfraClient(HttpClient httpClient, bool ownsHttpClient = false)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _ownsHttpClient = ownsHttpClient;
    }

    public async Task<SendEmailData> SendEmailAsync(
        SendEmailRequest request,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        Validate(request);

        using var message = new HttpRequestMessage(HttpMethod.Post, "/v1/emails")
        {
            Content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
            message.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);

        using var response = await SendWithRetryAsync(message, cancellationToken).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new MailInfraException(response.StatusCode, $"MailInfra request failed with {(int)response.StatusCode}.", body);

        var parsed = JsonSerializer.Deserialize<SendEmailResponse>(body, JsonOptions);
        if (parsed?.Data is null || string.IsNullOrWhiteSpace(parsed.Data.Id))
            throw new MailInfraException(response.StatusCode, "MailInfra returned an unexpected response.", body);

        return parsed.Data;
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Clone content for retry because HttpContent is single-use after send.
        var payload = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        var contentType = request.Content?.Headers.ContentType;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var attemptRequest = Clone(request, payload, contentType);
            var response = await _http.SendAsync(attemptRequest, cancellationToken).ConfigureAwait(false);

            if (attempt < 2 && IsTransient(response.StatusCode))
            {
                var delay = GetDelay(response, attempt);
                response.Dispose();
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                continue;
            }

            return response;
        }

        throw new InvalidOperationException("Unreachable.");
    }

    private static HttpRequestMessage Clone(HttpRequestMessage original, byte[]? payload, MediaTypeHeaderValue? contentType)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri);
        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        if (payload is not null)
        {
            clone.Content = new ByteArrayContent(payload);
            if (contentType is not null)
                clone.Content.Headers.ContentType = contentType;
        }

        return clone;
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.TooManyRequests ||
        (int)statusCode >= 500;

    private static TimeSpan GetDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta)
            return delta;
        if (response.Headers.RetryAfter?.Date is { } date)
        {
            var fromDate = date - DateTimeOffset.UtcNow;
            if (fromDate > TimeSpan.Zero) return fromDate;
        }
        return TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt));
    }

    private static void Validate(SendEmailRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.From)) throw new ArgumentException("From is required.", nameof(request));
        if (request.To is null || request.To.Count != 1 || string.IsNullOrWhiteSpace(request.To[0]))
            throw new ArgumentException("Exactly one recipient in To is required by MailInfra.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Subject) && string.IsNullOrWhiteSpace(request.Html) && string.IsNullOrWhiteSpace(request.Text))
            throw new ArgumentException("Subject and html/text are required when no template is used.", nameof(request));
    }

    private static HttpClient CreateHttpClient(MailInfraOptions options)
    {
        var http = new HttpClient { BaseAddress = options.BaseUri, Timeout = options.Timeout };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return http;
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
            _http.Dispose();
    }
}
