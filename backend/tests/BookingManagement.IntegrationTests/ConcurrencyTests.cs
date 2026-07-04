using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Domain.Entities;
using BookingManagement.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace BookingManagement.IntegrationTests;

public class ConcurrencyTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public ConcurrencyTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CreateBookingAsync_TwoConcurrentOverlappingRequests_OnlyOneSucceeds()
    {
        var resourceId = $"room-{Guid.NewGuid():N}";
        var start = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
        var end = start.AddHours(1);

        var task1 = CreateAsync(resourceId, "user-1", start, end);
        var task2 = CreateAsync(resourceId, "user-2", start, end);

        var results = await Task.WhenAll(task1, task2);

        var succeeded = results.Count(r => r.Succeeded);
        var overlapConflicts = results.Count(r => r.Exception is OverlappingBookingException);

        Assert.Equal(1, succeeded);
        Assert.Equal(1, overlapConflicts);
    }

    private async Task<BookingResult> CreateAsync(string resourceId, string userId, DateTime start, DateTime end)
    {
        using var scope = _fixture.Services.CreateScope();
        var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();

        try
        {
            var booking = await bookingService.CreateBookingAsync(resourceId, userId, start, end, CancellationToken.None);
            return BookingResult.Success(booking);
        }
        catch (Exception ex)
        {
            return BookingResult.Failure(ex);
        }
    }

    private record BookingResult(bool Succeeded, Booking? Booking, Exception? Exception)
    {
        public static BookingResult Success(Booking booking) => new(true, booking, null);
        public static BookingResult Failure(Exception exception) => new(false, null, exception);
    }
}
