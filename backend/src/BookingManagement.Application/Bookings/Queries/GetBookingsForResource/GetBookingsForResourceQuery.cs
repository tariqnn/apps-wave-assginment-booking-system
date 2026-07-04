using BookingManagement.Application.Common.Models;
using MediatR;

namespace BookingManagement.Application.Bookings.Queries.GetBookingsForResource;

public record GetBookingsForResourceQuery(
    string ResourceId,
    DateTime? From,
    DateTime? To,
    bool IncludeCancelled,
    int Page,
    int PageSize,
    string SortBy,
    bool Descending) : IRequest<PagedResult<Dtos.BookingDto>>;
