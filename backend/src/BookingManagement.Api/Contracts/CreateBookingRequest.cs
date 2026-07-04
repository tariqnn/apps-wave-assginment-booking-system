namespace BookingManagement.Api.Contracts;

public record CreateBookingRequest(string ResourceId, string UserId, DateTime StartUtc, DateTime EndUtc);
