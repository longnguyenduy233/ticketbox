namespace TicketBox.Api.Common;

/// <summary>
/// Consistent error envelope returned for every unhandled failure so clients can rely on one shape.
/// </summary>
public class ApiErrorResponse
{
    public int Status { get; set; }
    public string Message { get; set; } = string.Empty;

    // Populated only outside Production so stack traces are never leaked to end users.
    public string? Detail { get; set; }

    public string TraceId { get; set; } = string.Empty;
}
