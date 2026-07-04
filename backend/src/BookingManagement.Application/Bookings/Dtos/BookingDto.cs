namespace BookingManagement.Application.Bookings.Dtos;

public class BookingDto
{
    public Guid Id { get; set; }
    public string ResourceId { get; set; } = default!;
    public string UserId { get; set; } = default!;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public string Status { get; set; } = default!;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
