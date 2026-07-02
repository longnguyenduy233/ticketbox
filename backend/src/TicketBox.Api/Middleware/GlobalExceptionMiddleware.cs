using System.Diagnostics;
using System.Text.Json;
using TicketBox.Api.Common;

namespace TicketBox.Api.Middleware;

/// <summary>
/// Catches any unhandled exception and converts it into a consistent <see cref="ApiErrorResponse"/>.
/// Stack traces are only surfaced outside Production to avoid leaking internals.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Correlate the log entry with the response so a user-reported TraceId is searchable.
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}", traceId);

            await WriteErrorResponseAsync(context, ex, traceId);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception ex, string traceId)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var response = new ApiErrorResponse
        {
            Status = context.Response.StatusCode,
            Message = "An unexpected error occurred while processing your request.",
            TraceId = traceId,
            // Hide stack traces in Production; expose them elsewhere to aid debugging.
            Detail = _environment.IsDevelopment() ? ex.ToString() : null
        };

        var payload = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(payload);
    }
}
