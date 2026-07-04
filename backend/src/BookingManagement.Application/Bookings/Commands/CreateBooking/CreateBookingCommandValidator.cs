using FluentValidation;

namespace BookingManagement.Application.Bookings.Commands.CreateBooking;

public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.ResourceId).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(200);

        RuleFor(x => x.StartUtc).NotEqual(default(DateTime))
            .WithMessage("StartDateTime is required.");

        RuleFor(x => x.EndUtc)
            .GreaterThan(x => x.StartUtc)
            .WithMessage("EndDateTime must be after StartDateTime.");
    }
}
