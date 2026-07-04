using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Application.Common.Interfaces;
using BookingManagement.Domain.Entities;
using BookingManagement.Domain.Enums;
using BookingManagement.Domain.Exceptions;
using Moq;
using Xunit;

namespace BookingManagement.UnitTests.Application.Bookings;

public class BookingServiceTests
{
    private static readonly DateTime Start = new(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 7, 10, 11, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IBookingRepository> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly BookingManagement.Application.Bookings.Services.BookingService _sut;

    public BookingServiceTests()
    {
        // The real UnitOfWork wraps the operation in a transaction + resource lock;
        // for these unit tests we just need it to execute the delegate it's given.
        _unitOfWorkMock
            .Setup(u => u.ExecuteWithResourceLockAsync(
                It.IsAny<string>(), It.IsAny<Func<CancellationToken, Task<Booking>>>(), It.IsAny<CancellationToken>()))
            .Returns<string, Func<CancellationToken, Task<Booking>>, CancellationToken>(
                (_, operation, ct) => operation(ct));

        _sut = new BookingManagement.Application.Bookings.Services.BookingService(
            _repositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CreateBookingAsync_NoOverlap_AddsBookingAndSaves()
    {
        _repositoryMock
            .Setup(r => r.GetOverlappingAsync("room-1", Start, End, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var booking = await _sut.CreateBookingAsync("room-1", "user-1", Start, End, CancellationToken.None);

        Assert.Equal("room-1", booking.ResourceId);
        Assert.Equal("user-1", booking.UserId);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateBookingAsync_Overlap_ThrowsAndDoesNotAdd()
    {
        var existing = new Booking("room-1", "user-2", Start, End);

        _repositoryMock
            .Setup(r => r.GetOverlappingAsync("room-1", Start, End, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existing]);

        await Assert.ThrowsAsync<OverlappingBookingException>(
            () => _sut.CreateBookingAsync("room-1", "user-1", Start, End, CancellationToken.None));

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelBookingAsync_ExistingBooking_CancelsAndSaves()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);

        await _sut.CancelBookingAsync(booking.Id, CancellationToken.None);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CancelBookingAsync_UnknownBooking_ThrowsNotFound()
    {
        var bookingId = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(bookingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Booking?)null);

        await Assert.ThrowsAsync<BookingNotFoundException>(
            () => _sut.CancelBookingAsync(bookingId, CancellationToken.None));
    }

    [Fact]
    public async Task CancelBookingAsync_AlreadyCancelled_ThrowsAlreadyCancelled()
    {
        var booking = new Booking("room-1", "user-1", Start, End);
        booking.Cancel();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);

        await Assert.ThrowsAsync<BookingAlreadyCancelledException>(
            () => _sut.CancelBookingAsync(booking.Id, CancellationToken.None));
    }
}
