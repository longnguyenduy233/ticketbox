using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TicketBox.Core.Admin;
using TicketBox.Core.Enums;
using TicketBox.Core.Events;
using TicketBox.Core.Payments;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence.Configurations;

namespace TicketBox.UnitTests.Integration;

/// <summary>
/// End-to-end API flow (Phase 15): load event → reserve → pay → verify inventory and dashboard.
/// </summary>
[Trait("Category", "Integration")]
public class BookingFlowIntegrationTests : IClassFixture<TicketBoxWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client;
    private readonly TicketBoxWebApplicationFactory _factory;

    public BookingFlowIntegrationTests(TicketBoxWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CompleteBookingFlow_LoadsEvent_Reserves_Pays_AndUpdatesInventoryAndDashboard()
    {
        // 1. Load event — full inventory available.
        var initialEvent = await GetEventAsync();
        Assert.Equal(500, initialEvent.TotalTickets);
        Assert.Equal(500, initialEvent.RemainingTickets);
        Assert.Equal(BookingStatus.OnSale, initialEvent.BookingStatus);

        var vip = initialEvent.TicketTypes.Single(t => t.Name == "VIP");
        Assert.Equal(100, vip.RemainingQuantity);

        // 2. Reserve tickets — starts the hold.
        var reservation = await ReserveAsync(vip.Id, quantity: 2);
        Assert.Equal("Reserved", reservation.Status);
        Assert.Equal(2, reservation.Quantity);
        Assert.Equal(4_000_000m, reservation.TotalPrice);

        // 3. Inventory updated after reservation.
        var afterReserve = await GetEventAsync();
        Assert.Equal(498, afterReserve.RemainingTickets);
        Assert.Equal(98, afterReserve.TicketTypes.Single(t => t.Id == TicketTypeConfiguration.VipId).RemainingQuantity);

        // Active hold visible on the dashboard before payment.
        var dashboardAfterReserve = await GetDashboardAsync();
        Assert.Equal(2, dashboardAfterReserve.ReservedTickets);
        Assert.Equal(0, dashboardAfterReserve.SoldTickets);
        Assert.Single(dashboardAfterReserve.ActiveReservations);

        // 4. Payment completes the booking.
        var order = await PayAsync(reservation.ReservationId);
        Assert.Equal(reservation.ReservationId, order.ReservationId);
        Assert.Equal("Success", order.PaymentStatus);
        Assert.Equal(4_000_000m, order.TotalAmount);

        // 5. Dashboard reflects the sale; hold cleared.
        var dashboardAfterPay = await GetDashboardAsync();
        Assert.Equal(2, dashboardAfterPay.SoldTickets);
        Assert.Equal(0, dashboardAfterPay.ReservedTickets);
        Assert.Equal(4_000_000m, dashboardAfterPay.TotalRevenue);
        Assert.Empty(dashboardAfterPay.ActiveReservations);

        // Inventory stays at post-reserve levels (decremented at reserve time, not payment).
        var afterPay = await GetEventAsync();
        Assert.Equal(498, afterPay.RemainingTickets);
    }

    private async Task<EventSummary> GetEventAsync()
    {
        var response = await _client.GetAsync("/api/events");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<EventSummary>(JsonOptions);
        Assert.NotNull(summary);
        return summary;
    }

    private async Task<DashboardStats> GetDashboardAsync()
    {
        var response = await _client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<DashboardStats>(JsonOptions);
        Assert.NotNull(stats);
        return stats;
    }

    private async Task<ReservationResult> ReserveAsync(Guid ticketTypeId, int quantity)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reservations");
        request.Headers.Add("X-User-Id", _factory.UserId.ToString());
        request.Content = JsonContent.Create(new ReserveTicketRequest(ticketTypeId, quantity));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var reservation = await response.Content.ReadFromJsonAsync<ReservationResult>(JsonOptions);
        Assert.NotNull(reservation);
        return reservation;
    }

    private async Task<PaymentResult> PayAsync(Guid reservationId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/payments");
        request.Headers.Add("X-User-Id", _factory.UserId.ToString());
        request.Content = JsonContent.Create(new CreatePaymentRequest(reservationId));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = await response.Content.ReadFromJsonAsync<PaymentResult>(JsonOptions);
        Assert.NotNull(order);
        return order;
    }
}
