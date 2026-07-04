using BookingManagement.Application;
using BookingManagement.Infrastructure;
using BookingManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BookingManagement.IntegrationTests;

// Spins up the real DI graph (Application + Infrastructure) against a
// throwaway LocalDB database so the concurrency guard can be exercised
// through actual transactions/locks instead of mocks.
public class DatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=BookingManagementDb_IntegrationTests_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    public IServiceProvider Services { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BookingDatabase"] = _connectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(configuration);
        Services = services.BuildServiceProvider();

        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await context.Database.EnsureDeletedAsync();
    }
}
