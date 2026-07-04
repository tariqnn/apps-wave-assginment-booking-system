using AutoMapper;
using BookingManagement.Application.Bookings.Dtos;
using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Application.Common.Models;
using MediatR;

namespace BookingManagement.Application.Bookings.Queries.GetBookingsForResource;

public class GetBookingsForResourceQueryHandler
    : IRequestHandler<GetBookingsForResourceQuery, PagedResult<BookingDto>>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;

    public GetBookingsForResourceQueryHandler(IBookingRepository bookingRepository, IMapper mapper)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
    }

    public async Task<PagedResult<BookingDto>> Handle(
        GetBookingsForResourceQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _bookingRepository.GetForResourceAsync(
            request.ResourceId,
            request.From,
            request.To,
            request.IncludeCancelled,
            request.SortBy,
            request.Descending,
            request.Page,
            request.PageSize,
            cancellationToken);

        return new PagedResult<BookingDto>
        {
            Items = _mapper.Map<List<BookingDto>>(items),
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }
}
