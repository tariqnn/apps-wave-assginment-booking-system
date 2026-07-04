using System.Linq.Expressions;
using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Domain.Entities;
using BookingManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookingManagement.Infrastructure.Persistence.Repositories;

public class BookingRepository : IBookingRepository
{
    private readonly BookingDbContext _context;

    public BookingRepository(BookingDbContext context)
    {
        _context = context;
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => _context.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<List<Booking>> GetOverlappingAsync(
        string resourceId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
        => _context.Bookings
            .Where(b => b.ResourceId == resourceId
                && b.Status == BookingStatus.Confirmed
                && b.StartUtc < endUtc
                && startUtc < b.EndUtc)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetForResourceAsync(
        string resourceId,
        DateTime? fromUtc,
        DateTime? toUtc,
        bool includeCancelled,
        string sortBy,
        bool descending,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _context.Bookings.Where(b => b.ResourceId == resourceId);

        if (!includeCancelled)
            query = query.Where(b => b.Status == BookingStatus.Confirmed);

        // Same half-open intersection test as the overlap check: return anything
        // whose window touches [fromUtc, toUtc).
        if (fromUtc.HasValue)
            query = query.Where(b => b.EndUtc > fromUtc.Value);

        if (toUtc.HasValue)
            query = query.Where(b => b.StartUtc < toUtc.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        query = ApplySort(query, sortBy, descending);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken)
        => await _context.Bookings.AddAsync(booking, cancellationToken);

    private static IQueryable<Booking> ApplySort(IQueryable<Booking> query, string sortBy, bool descending)
    {
        Expression<Func<Booking, object>> keySelector = sortBy.ToLowerInvariant() switch
        {
            "endutc" => b => b.EndUtc,
            "createdatutc" => b => b.CreatedAtUtc,
            _ => b => b.StartUtc
        };

        return descending ? query.OrderByDescending(keySelector) : query.OrderBy(keySelector);
    }
}
