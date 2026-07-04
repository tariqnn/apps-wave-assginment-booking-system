using BookingManagement.Application.Bookings.Commands.CreateBooking;
using FluentValidation.TestHelper;
using Xunit;

namespace BookingManagement.UnitTests.Application.Bookings;

public class CreateBookingCommandValidatorTests
{
    private static readonly DateTime Start = new(2026, 7, 10, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 7, 10, 11, 0, 0, DateTimeKind.Utc);

    private readonly CreateBookingCommandValidator _validator = new();

    [Fact]
    public void Valid_Command_PassesValidation()
    {
        var command = new CreateBookingCommand("room-1", "user-1", Start, End);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_ResourceId_FailsValidation()
    {
        var command = new CreateBookingCommand("", "user-1", Start, End);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.ResourceId);
    }

    [Fact]
    public void Empty_UserId_FailsValidation()
    {
        var command = new CreateBookingCommand("room-1", "", Start, End);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Fact]
    public void EndBeforeStart_FailsValidation()
    {
        var command = new CreateBookingCommand("room-1", "user-1", End, Start);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.EndUtc);
    }

    [Fact]
    public void EndEqualToStart_FailsValidation()
    {
        var command = new CreateBookingCommand("room-1", "user-1", Start, Start);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.EndUtc);
    }
}
