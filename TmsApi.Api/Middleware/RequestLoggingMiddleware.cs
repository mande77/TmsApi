using System.Diagnostics;

#pragma warning disable CA1050
namespace TmsApi.Api.Middleware;

public class RequestLoggingMiddleware
#pragma warning restore CA1050
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId = System.Guid.NewGuid().ToString("N")[..8];

        context.Response.Headers["X-Correlation-Id"] = correlationId;

        _logger.LogInformation(
            "Request Started: {Method} {Path} [Correlation ID: {CorrelationId}]",
            context.Request.Method,
            context.Request.Path,
            correlationId);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            _logger.LogInformation(
                "Request Finished: {StatusCode} in {ElapsedMs}ms [Correlation ID: {CorrelationId}]",
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                correlationId);
        }
    }
}