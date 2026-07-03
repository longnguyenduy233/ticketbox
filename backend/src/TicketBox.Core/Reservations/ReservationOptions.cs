namespace TicketBox.Core.Reservations;

/// <summary>
/// Configurable reservation policy. Hold duration is fixed by the spec at 5 minutes but kept
/// configurable; max quantity per reservation caps how many tickets one request may hold.
/// </summary>
public class ReservationOptions
{
    public const string SectionName = "Reservation";

    public int HoldMinutes { get; set; } = 5;

    public int MaxQuantityPerReservation { get; set; } = 10;

    // How often the background worker sweeps for and releases expired reservations.
    public int CleanupIntervalSeconds { get; set; } = 30;

    public TimeSpan HoldDuration => TimeSpan.FromMinutes(HoldMinutes);
}
