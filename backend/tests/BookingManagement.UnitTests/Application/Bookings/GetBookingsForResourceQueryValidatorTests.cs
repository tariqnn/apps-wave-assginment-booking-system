using BookingManagement.Application.Bookings.Queries.GetBookingsForResource;
using FluentValidation.TestHelper;
using Xunit;

namespace BookingManagement.UnitTests.Application.Bookings;

public class GetBookingsForResourceQueryValidatorTests
{
    private readonly GetBookingsForResourceQueryValidator _validator = new();

    private static GetBookingsForResourceQuery ValidQuery() => new(
        ResourceId: "room-1",
        From: null,
        To: null,
        IncludeCancelled: false,
        Page: 1,
        PageSize: 20,
        SortBy: "startUtc",
        Descending: false);

    [Fact]
    public void Valid_Query_PassesValidation()
    {
        var result = _validator.TestValidate(ValidQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Empty_ResourceId_FailsValidation()
    {
        var query = ValidQuery() with { ResourceId = "" };

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(q => q.ResourceId);
    }

    [Fact]
    public void PageLessThanOne_FailsValidation()
    {
        var query = ValidQuery() with { Page = 0 };

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(q => q.Page);
    }

    [Fact]
    public void PageSizeTooLarge_FailsValidation()
    {
        var query = ValidQuery() with { PageSize = 500 };

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(q => q.PageSize);
    }

    [Fact]
    public void UnknownSortField_FailsValidation()
    {
        var query = ValidQuery() with { SortBy = "notARealField" };

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(q => q.SortBy);
    }

    [Fact]
    public void ToBeforeFrom_FailsValidation()
    {
        var query = ValidQuery() with
        {
            From = new DateTime(2026, 7, 10, 0, 0, 0, DateTimeKind.Utc),
            To = new DateTime(2026, 7, 9, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = _validator.TestValidate(query);

        Assert.False(result.IsValid);
    }
}
