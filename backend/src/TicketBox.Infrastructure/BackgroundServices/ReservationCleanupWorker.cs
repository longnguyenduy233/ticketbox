using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Reservations;

namespace TicketBox.Infrastructure.BackgroundServices;

/// <summary>
/// Hosted service that periodically releases expired reservations back to inventory (default
/// every 30s). Each pass is resilient: transient failures are logged and the loop continues so
/// one bad sweep never stops future cleanups. Broadcasting the inventory change to connected
/// clients is added in Phase 11 (WebSocket).
/// </summary>
public class ReservationCleanupWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReservationOptions _options;
    private readonly ILogger<ReservationCleanupWorker> _logger;

    public ReservationCleanupWorker(
        IServiceScopeFactory scopeFactory,
        ReservationOptions options,
        ILogger<ReservationCleanupWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.CleanupIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        _logger.LogInformation(
            "Reservation cleanup worker started; sweeping every {IntervalSeconds}s.",
            _options.CleanupIntervalSeconds);

        // Sweep once at startup, then on every tick until the host shuts down.
        try
        {
            do
            {
                await SweepAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Expected on graceful shutdown.
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        try
        {
            // The worker is a singleton, so resolve the scoped reservation service per pass.
            using var scope = _scopeFactory.CreateScope();
            var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();

            var expired = await reservationService.ExpireDueReservationsAsync(cancellationToken);
            if (expired > 0)
            {
                _logger.LogInformation(
                    "Released {Count} expired reservation(s) back to inventory.", expired);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Keep the loop alive; a transient DB blip shouldn't kill the worker.
            _logger.LogError(ex, "Reservation cleanup sweep failed; will retry next interval.");
        }
    }
}
