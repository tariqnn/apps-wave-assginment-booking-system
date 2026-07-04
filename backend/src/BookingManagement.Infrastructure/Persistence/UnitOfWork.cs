using System.Data;
using System.Data.Common;
using BookingManagement.Application.Common.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BookingManagement.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly BookingDbContext _context;

    public UnitOfWork(BookingDbContext context)
    {
        _context = context;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
        => _context.SaveChangesAsync(cancellationToken);

    public async Task<T> ExecuteWithResourceLockAsync<T>(
        string resourceId, Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            await AcquireResourceLockAsync(resourceId, transaction.GetDbTransaction(), cancellationToken);

            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    // sp_getapplock takes an exclusive, transaction-scoped lock keyed by resourceId.
    // A second concurrent call for the same resource blocks here until the first
    // transaction commits or rolls back, so the two overlap checks can never race.
    private async Task AcquireResourceLockAsync(
        string resourceId, DbTransaction transaction, CancellationToken cancellationToken)
    {
        var connection = _context.Database.GetDbConnection();

        await using var command = connection.CreateCommand();
        command.CommandText = "sp_getapplock";
        command.CommandType = CommandType.StoredProcedure;
        command.Transaction = transaction;

        command.Parameters.Add(new SqlParameter("@Resource", $"Booking:{resourceId}"));
        command.Parameters.Add(new SqlParameter("@LockMode", "Exclusive"));
        command.Parameters.Add(new SqlParameter("@LockOwner", "Transaction"));
        command.Parameters.Add(new SqlParameter("@LockTimeout", 10_000));

        var returnValue = new SqlParameter
        {
            Direction = ParameterDirection.ReturnValue,
            SqlDbType = SqlDbType.Int
        };
        command.Parameters.Add(returnValue);

        await command.ExecuteNonQueryAsync(cancellationToken);

        var lockResult = (int)returnValue.Value!;
        if (lockResult < 0)
        {
            throw new InvalidOperationException(
                $"Could not acquire a booking lock for resource '{resourceId}' (sp_getapplock returned {lockResult}).");
        }
    }
}
