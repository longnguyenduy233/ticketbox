using System.Diagnostics;
using System.Text.Json;
using TicketBox.Api.Common;
using TicketBox.Core.Exceptions;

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

            var (statusCode, message) = MapException(ex);

            // Expected domain failures are warnings; unexpected ones are errors worth alerting on.
            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}", traceId);
            }
            else
            {
                _logger.LogWarning(ex, "Handled domain exception. TraceId: {TraceId}", traceId);
            }

            await WriteErrorResponseAsync(context, ex, traceId, statusCode, message);
        }
    }

    // Translate known domain exceptions into client-facing status codes; everything else is a 500.
    private static (int StatusCode, string Message) MapException(Exception ex) => ex switch
    {
        ValidationException => (StatusCodes.Status400BadRequest, ex.Message),
        NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
        InsufficientInventoryException => (StatusCodes.Status409Conflict, ex.Message),
        ConcurrencyConflictException => (StatusCodes.Status409Conflict, ex.Message),
        ReservationExpiredException => (StatusCodes.Status409Conflict, ex.Message),
        _ => (StatusCodes.Status500InternalServerError,
            "An unexpected error occurred while processing your request."),
    };

    private async Task WriteErrorResponseAsync(
        HttpContext context,
        Exception ex,
        string traceId,
        int statusCode,
        string message)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = new ApiErrorResponse
        {
            Status = statusCode,
            Message = message,
            TraceId = traceId,
            // Only expose stack traces for unexpected (500) errors outside Production.
            Detail = statusCode == StatusCodes.Status500InternalServerError && _environment.IsDevelopment()
                ? ex.ToString()
                : null
        };

        var payload = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(payload);
    }
}
