using System.Diagnostics;

namespace PagueVeloz.Api.Middleware;

/// <summary>
/// Middleware para métricas de performance.
/// Registra tempo de execução de cada requisição e adiciona headers de diagnóstico.
/// </summary>
public sealed class PerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceMiddleware> _logger;

    public PerformanceMiddleware(RequestDelegate next, ILogger<PerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8];

        // Registrar callback para adicionar headers antes da resposta ser enviada
        context.Response.OnStarting(state =>
        {
            var (sw, id) = ((Stopwatch, string))state;
            sw.Stop();
            context.Response.Headers["X-Request-Id"] = id;
            context.Response.Headers["X-Response-Time-Ms"] = sw.ElapsedMilliseconds.ToString();
            return Task.CompletedTask;
        }, (stopwatch, requestId));

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;

            var logLevel = elapsedMs switch
            {
                > 5000 => LogLevel.Error,
                > 2000 => LogLevel.Warning,
                _ => LogLevel.Information
            };

            _logger.Log(logLevel,
                "[{RequestId}] {Method} {Path} respondeu {StatusCode} em {ElapsedMs}ms",
                requestId,
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                elapsedMs);
        }
    }
}
