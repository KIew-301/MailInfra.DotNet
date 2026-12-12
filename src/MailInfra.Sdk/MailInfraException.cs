using System.Net;

namespace MailInfra.Sdk;

public sealed class MailInfraException : Exception
{
    public MailInfraException(HttpStatusCode statusCode, string message, string? responseBody = null)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public HttpStatusCode StatusCode { get; }
    public string? ResponseBody { get; }
}
