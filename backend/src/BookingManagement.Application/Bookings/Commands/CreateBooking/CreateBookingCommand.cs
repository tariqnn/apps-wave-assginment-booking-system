using BookingManagement.Application.Bookings.Dtos;
using MediatR;

namespace BookingManagement.Application.Bookings.Commands.CreateBooking;

public record CreateBookingCommand(
    string ResourceId,
    string UserId,
    DateTime StartUtc,
    DateTime EndUtc) : IRequest<BookingDto>;
