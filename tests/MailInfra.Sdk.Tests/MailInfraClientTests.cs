using System.Net;
using System.Text;
using System.Text.Json;

namespace MailInfra.Sdk.Tests;

public sealed class MailInfraClientTests
{
    [Fact]
    public async Task SendEmailAsync_SendsBearerJsonAndIdempotencyKey()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted)
        {
            Content = new StringContent("{\"data\":{\"id\":\"msg_1\",\"status\":\"QUEUED\",\"skipped_recipients\":[]}}", Encoding.UTF8, "application/json")
        });
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://app.mailinfra.ru") };
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "mi_test_123");
        var client = new MailInfraClient(http);

        var result = await client.SendEmailAsync(new SendEmailRequest
        {
            From = "hello@example.com",
            To = ["user@example.com"],
            Subject = "Hi",
            Html = "<p>Hello</p>"
        }, idempotencyKey: "order-1");

        Assert.Equal("msg_1", result.Id);
        Assert.Equal("QUEUED", result.Status);
        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/v1/emails", handler.LastRequest.RequestUri!.PathAndQuery);
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization?.Scheme);
        Assert.Equal("mi_test_123", handler.LastRequest.Headers.Authorization?.Parameter);
        Assert.Equal("order-1", handler.LastRequest.Headers.GetValues("Idempotency-Key").Single());

        var body = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal("hello@example.com", body.RootElement.GetProperty("from").GetString());
        Assert.Equal("user@example.com", body.RootElement.GetProperty("to")[0].GetString());
    }

    [Fact]
    public async Task SendEmailAsync_RetriesOn429()
    {
        var calls = 0;
        var handler = new StubHandler(_ =>
        {
            calls++;
            if (calls == 1)
                return new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("{\"error\":{}}") };
            return new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("{\"data\":{\"id\":\"msg_2\",\"status\":\"QUEUED\",\"skipped_recipients\":[]}}", Encoding.UTF8, "application/json")
            };
        });
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://app.mailinfra.ru") };
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "mi_test_123");
        var client = new MailInfraClient(http);

        var result = await client.SendEmailAsync(new SendEmailRequest
        {
            From = "hello@example.com",
            To = ["user@example.com"],
            Subject = "Hi",
            Text = "Hello"
        });

        Assert.Equal("msg_2", result.Id);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task SendEmailAsync_ThrowsOnApiError()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent("{\"error\":{\"code\":\"invalid\"}}", Encoding.UTF8, "application/json")
        });
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://app.mailinfra.ru") };
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "mi_test_123");
        var client = new MailInfraClient(http);

        var ex = await Assert.ThrowsAsync<MailInfraException>(() => client.SendEmailAsync(new SendEmailRequest
        {
            From = "hello@example.com",
            To = ["user@example.com"],
            Subject = "Hi",
            Text = "Hello"
        }));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, ex.StatusCode);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return responder(request);
        }
    }
}
