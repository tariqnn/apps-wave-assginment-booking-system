namespace BookingManagement.Domain.Exceptions;

public class BookingAlreadyCancelledException : Exception
{
    public Guid BookingId { get; }

    public BookingAlreadyCancelledException(Guid bookingId)
        : base($"Booking '{bookingId}' has already been cancelled.")
    {
        BookingId = bookingId;
    }
}
