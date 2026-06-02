using System.Diagnostics;

namespace backend.Middleware;

/// <summary>
/// One-line HTTP access logs (method, path, status, duration).
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldSkip(context.Request.Path))
        {
            await next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            LogRequest(context, stopwatch.Elapsed.TotalMilliseconds);
        }
    }

    private static bool ShouldSkip(PathString path)
    {
        var value = path.Value;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase);
    }

    private void LogRequest(HttpContext context, double durationMs)
    {
        var statusCode = context.Response.StatusCode;
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "/";

        if (statusCode >= 500)
        {
            logger.LogError(
                "HTTP {Method} {Path} -> {StatusCode} ({DurationMs:F0} ms)",
                method,
                path,
                statusCode,
                durationMs);
            return;
        }

        if (statusCode >= 400)
        {
            logger.LogWarning(
                "HTTP {Method} {Path} -> {StatusCode} ({DurationMs:F0} ms)",
                method,
                path,
                statusCode,
                durationMs);
            return;
        }

        logger.LogInformation(
            "HTTP {Method} {Path} -> {StatusCode} ({DurationMs:F0} ms)",
            method,
            path,
            statusCode,
            durationMs);
    }
}
