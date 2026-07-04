using BookingManagement.Api.Contracts;
using BookingManagement.Application.Bookings.Commands.CancelBooking;
using BookingManagement.Application.Bookings.Commands.CreateBooking;
using BookingManagement.Application.Bookings.Dtos;
using BookingManagement.Application.Bookings.Queries.GetBookingsForResource;
using BookingManagement.Application.Common.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BookingManagement.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController : ControllerBase
{
    private readonly ISender _sender;

    public BookingsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>Creates a booking for a resource, rejecting it if the time window overlaps an existing one.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingDto>> Create(
        [FromBody] CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateBookingCommand(request.ResourceId, request.UserId, request.StartUtc, request.EndUtc);
        var booking = await _sender.Send(command, cancellationToken);

        return CreatedAtAction(nameof(GetForResource), new { resourceId = booking.ResourceId }, booking);
    }

    /// <summary>Returns the bookings for a resource, optionally filtered by date range and paged.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BookingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetForResource(
        [FromQuery] string resourceId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] bool includeCancelled = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "startUtc",
        [FromQuery] bool descending = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetBookingsForResourceQuery(
            resourceId, from, to, includeCancelled, page, pageSize, sortBy, descending);

        var result = await _sender.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>Cancels a booking (soft delete) — it stays in history but is excluded from overlap checks and default listings.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await _sender.Send(new CancelBookingCommand(id), cancellationToken);
        return NoContent();
    }
}
