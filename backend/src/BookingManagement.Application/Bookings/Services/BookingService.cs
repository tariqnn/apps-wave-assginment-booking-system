using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Application.Common.Interfaces;
using BookingManagement.Domain.Entities;
using BookingManagement.Domain.Exceptions;

namespace BookingManagement.Application.Bookings.Services;

public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BookingService(IBookingRepository bookingRepository, IUnitOfWork unitOfWork)
    {
        _bookingRepository = bookingRepository;
        _unitOfWork = unitOfWork;
    }

    public Task<Booking> CreateBookingAsync(
        string resourceId, string userId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
    {
        // The lock + re-check-inside-transaction is what stops two concurrent requests
        // for the same resource from both seeing "no overlap" and both inserting.
        return _unitOfWork.ExecuteWithResourceLockAsync(resourceId, async token =>
        {
            var overlapping = await _bookingRepository.GetOverlappingAsync(resourceId, startUtc, endUtc, token);
            if (overlapping.Count > 0)
                throw new OverlappingBookingException(resourceId);

            var booking = new Booking(resourceId, userId, startUtc, endUtc);
            await _bookingRepository.AddAsync(booking, token);
            await _unitOfWork.SaveChangesAsync(token);

            return booking;
        }, cancellationToken);
    }

    public async Task CancelBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(bookingId, cancellationToken)
            ?? throw new BookingNotFoundException(bookingId);

        booking.Cancel();

        // If another request cancelled/modified this booking first, RowVersion won't
        // match and EF throws DbUpdateConcurrencyException here.
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
