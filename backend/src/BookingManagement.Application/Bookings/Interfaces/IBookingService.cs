using BookingManagement.Domain.Entities;

namespace BookingManagement.Application.Bookings.Interfaces;

public interface IBookingService
{
    Task<Booking> CreateBookingAsync(
        string resourceId, string userId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);

    Task CancelBookingAsync(Guid bookingId, CancellationToken cancellationToken);
}
