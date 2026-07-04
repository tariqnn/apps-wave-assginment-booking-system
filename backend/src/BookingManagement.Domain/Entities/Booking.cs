using BookingManagement.Domain.Enums;
using BookingManagement.Domain.Exceptions;

namespace BookingManagement.Domain.Entities;

public class Booking
{
    public Guid Id { get; private set; }
    public string ResourceId { get; private set; } = default!;
    public string UserId { get; private set; } = default!;
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public BookingStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    // Concurrency token (SQL Server rowversion), protects against lost updates on Cancel.
    public byte[] RowVersion { get; private set; } = default!;

    private Booking()
    {
        // EF Core
    }

    public Booking(string resourceId, string userId, DateTime startUtc, DateTime endUtc)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
            throw new ArgumentException("ResourceId is required.", nameof(resourceId));

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId is required.", nameof(userId));

        if (endUtc <= startUtc)
            throw new ArgumentException("EndDateTime must be after StartDateTime.", nameof(endUtc));

        Id = Guid.NewGuid();
        ResourceId = resourceId;
        UserId = userId;
        StartUtc = startUtc;
        EndUtc = endUtc;
        Status = BookingStatus.Confirmed;
        CreatedAtUtc = DateTime.UtcNow;
    }

    // Overlap defined on a half-open interval [Start, End): a booking that ends exactly
    // when another starts does not overlap it (back-to-back bookings are allowed).
    public bool OverlapsWith(DateTime otherStartUtc, DateTime otherEndUtc)
        => StartUtc < otherEndUtc && otherStartUtc < EndUtc;

    public void Cancel()
    {
        if (Status == BookingStatus.Cancelled)
            throw new BookingAlreadyCancelledException(Id);

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = DateTime.UtcNow;
    }
}
