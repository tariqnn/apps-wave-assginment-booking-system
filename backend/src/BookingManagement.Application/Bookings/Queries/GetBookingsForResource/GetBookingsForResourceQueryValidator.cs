using FluentValidation;

namespace BookingManagement.Application.Bookings.Queries.GetBookingsForResource;

public class GetBookingsForResourceQueryValidator : AbstractValidator<GetBookingsForResourceQuery>
{
    private static readonly string[] AllowedSortFields = ["startutc", "endutc", "createdatutc"];

    public GetBookingsForResourceQueryValidator()
    {
        RuleFor(x => x.ResourceId).NotEmpty();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.SortBy)
            .Must(sortBy => AllowedSortFields.Contains(sortBy.ToLowerInvariant()))
            .WithMessage($"sortBy must be one of: {string.Join(", ", AllowedSortFields)}");

        RuleFor(x => x)
            .Must(x => !x.From.HasValue || !x.To.HasValue || x.To >= x.From)
            .WithMessage("'to' must be on or after 'from'.");
    }
}
