using MediatR;

namespace BookingManagement.Application.Bookings.Commands.CancelBooking;

public record CancelBookingCommand(Guid BookingId) : IRequest;
