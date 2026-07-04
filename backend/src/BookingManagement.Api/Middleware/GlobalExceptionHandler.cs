using BookingManagement.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingManagement.Api.Middleware;

// Single place that turns any exception bubbling out of a request into a
// consistent ProblemDetails response, so controllers stay free of try/catch.
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, errors) = Map(exception);

        if (statusCode == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
        else
            _logger.LogWarning("{Title}: {Detail}", title, detail);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        if (errors is not null)
            problemDetails.Extensions["errors"] = errors;

        httpContext.Response.ContentType = "application/problem+json";
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }

    private static (int StatusCode, string Title, string? Detail, object? Errors) Map(Exception exception) => exception switch
    {
        ValidationException validationException => (
            StatusCodes.Status400BadRequest,
            "Validation failed",
            "One or more fields are invalid.",
            validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

        BookingNotFoundException notFound => (
            StatusCodes.Status404NotFound,
            "Booking not found",
            notFound.Message,
            null),

        OverlappingBookingException overlap => (
            StatusCodes.Status409Conflict,
            "Booking overlap",
            overlap.Message,
            null),

        BookingAlreadyCancelledException alreadyCancelled => (
            StatusCodes.Status409Conflict,
            "Booking already cancelled",
            alreadyCancelled.Message,
            null),

        DbUpdateConcurrencyException => (
            StatusCodes.Status409Conflict,
            "Concurrency conflict",
            "This booking was changed by another request. Refresh and try again.",
            null),

        _ => (
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred",
            "Please try again later.",
            null)
    };
}
