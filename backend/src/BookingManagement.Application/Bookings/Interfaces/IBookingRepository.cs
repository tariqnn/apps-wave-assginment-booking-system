using BookingManagement.Domain.Entities;

namespace BookingManagement.Application.Bookings.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<List<Booking>> GetOverlappingAsync(
        string resourceId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetForResourceAsync(
        string resourceId,
        DateTime? fromUtc,
        DateTime? toUtc,
        bool includeCancelled,
        string sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task AddAsync(Booking booking, CancellationToken cancellationToken);
}
