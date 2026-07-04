using BookingManagement.Application.Bookings.Interfaces;
using MediatR;

namespace BookingManagement.Application.Bookings.Commands.CancelBooking;

public class CancelBookingCommandHandler : IRequestHandler<CancelBookingCommand>
{
    private readonly IBookingService _bookingService;

    public CancelBookingCommandHandler(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    public async Task Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        await _bookingService.CancelBookingAsync(request.BookingId, cancellationToken);
    }
}
