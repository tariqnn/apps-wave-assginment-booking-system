namespace BookingManagement.Domain.Exceptions;

public class OverlappingBookingException : Exception
{
    public string ResourceId { get; }

    public OverlappingBookingException(string resourceId)
        : base($"Resource '{resourceId}' already has a booking that overlaps with the requested time window.")
    {
        ResourceId = resourceId;
    }
}
