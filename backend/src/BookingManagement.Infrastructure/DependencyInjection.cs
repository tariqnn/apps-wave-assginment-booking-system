using BookingManagement.Application.Bookings.Interfaces;
using BookingManagement.Application.Common.Interfaces;
using BookingManagement.Infrastructure.Persistence;
using BookingManagement.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookingManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("BookingDatabase")
            ?? throw new InvalidOperationException("Connection string 'BookingDatabase' was not configured.");

        services.AddDbContext<BookingDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
