using System.Text.RegularExpressions;
using Serilog.Context;

namespace TrainBooking.Api.Http;

/// <summary>
/// Gives every request one id that follows it through nginx, the API and the logs.
/// The id comes from the <c>X-Request-Id</c> header (set by nginx) when it looks safe,
/// otherwise a new one is made. It is logged as <c>CorrelationId</c>, used as the
/// <c>traceId</c> of problem responses and sent back in the <c>X-Request-Id</c> response header.
/// </summary>
public sealed partial class RequestIdMiddleware
{
    public const string HeaderName = "X-Request-Id";
    private const string LogPropertyName = "CorrelationId";

    private readonly RequestDelegate _next;

    public RequestIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        var requestId = httpContext.Request.Headers[HeaderName].ToString();

        // Only short, plain ids are taken over, so a client cannot put arbitrary text into the logs.
        if (!SafeRequestId().IsMatch(requestId))
            requestId = Guid.NewGuid().ToString("N");

        httpContext.TraceIdentifier = requestId;
        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.Headers[HeaderName] = requestId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(LogPropertyName, requestId))
        {
            await _next(httpContext);
        }
    }

    [GeneratedRegex("^[A-Za-z0-9._:-]{1,64}$")]
    private static partial Regex SafeRequestId();
}
