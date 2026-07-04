using BookingManagement.Domain.Entities;
using BookingManagement.Domain.Enums;
using BookingManagement.Domain.Exceptions;
using Xunit;

namespace BookingManagement.UnitTests.Domain;

public class BookingTests
{
    private static readonly DateTime Start = new(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 7, 10, 11, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_ValidInput_CreatesConfirmedBooking()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.NotEqual(Guid.Empty, booking.Id);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Null(booking.CancelledAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_MissingResourceId_Throws(string? resourceId)
    {
        Assert.Throws<ArgumentException>(() => new Booking(resourceId!, "user-1", Start, End));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_MissingUserId_Throws(string? userId)
    {
        Assert.Throws<ArgumentException>(() => new Booking("room-1", userId!, Start, End));
    }

    [Fact]
    public void Constructor_EndEqualToStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Booking("room-1", "user-1", Start, Start));
    }

    [Fact]
    public void Constructor_EndBeforeStart_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Booking("room-1", "user-1", End, Start));
    }

    [Fact]
    public void OverlapsWith_BackToBackAfter_DoesNotOverlap()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        // Another booking starting exactly when this one ends.
        Assert.False(booking.OverlapsWith(End, End.AddHours(1)));
    }

    [Fact]
    public void OverlapsWith_BackToBackBefore_DoesNotOverlap()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        // Another booking ending exactly when this one starts.
        Assert.False(booking.OverlapsWith(Start.AddHours(-1), Start));
    }

    [Fact]
    public void OverlapsWith_PartialOverlapAtStart_Overlaps()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.True(booking.OverlapsWith(Start.AddMinutes(-30), Start.AddMinutes(30)));
    }

    [Fact]
    public void OverlapsWith_PartialOverlapAtEnd_Overlaps()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.True(booking.OverlapsWith(End.AddMinutes(-30), End.AddMinutes(30)));
    }

    [Fact]
    public void OverlapsWith_FullyContainedWithin_Overlaps()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.True(booking.OverlapsWith(Start.AddMinutes(10), End.AddMinutes(-10)));
    }

    [Fact]
    public void OverlapsWith_FullyEncompassing_Overlaps()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.True(booking.OverlapsWith(Start.AddHours(-1), End.AddHours(1)));
    }

    [Fact]
    public void OverlapsWith_IdenticalWindow_Overlaps()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        Assert.True(booking.OverlapsWith(Start, End));
    }

    [Fact]
    public void Cancel_ConfirmedBooking_SetsStatusAndTimestamp()
    {
        var booking = new Booking("room-1", "user-1", Start, End);

        booking.Cancel();

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.NotNull(booking.CancelledAtUtc);
    }

    [Fact]
    public void Cancel_AlreadyCancelledBooking_Throws()
    {
        var booking = new Booking("room-1", "user-1", Start, End);
        booking.Cancel();

        Assert.Throws<BookingAlreadyCancelledException>(booking.Cancel);
    }
}
