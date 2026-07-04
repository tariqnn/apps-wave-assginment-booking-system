using AutoMapper;
using BookingManagement.Application.Bookings.Dtos;
using BookingManagement.Application.Bookings.Interfaces;
using MediatR;

namespace BookingManagement.Application.Bookings.Commands.CreateBooking;

public class CreateBookingCommandHandler : IRequestHandler<CreateBookingCommand, BookingDto>
{
    private readonly IBookingService _bookingService;
    private readonly IMapper _mapper;

    public CreateBookingCommandHandler(IBookingService bookingService, IMapper mapper)
    {
        _bookingService = bookingService;
        _mapper = mapper;
    }

    public async Task<BookingDto> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CreateBookingAsync(
            request.ResourceId, request.UserId, request.StartUtc, request.EndUtc, cancellationToken);

        return _mapper.Map<BookingDto>(booking);
    }
}
