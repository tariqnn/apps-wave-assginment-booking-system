namespace BookingManagement.Application.Common.Interfaces;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="operation"/> inside a database transaction, holding an
    /// exclusive per-resource lock for its duration so that concurrent attempts to
    /// book the same resource are serialized instead of racing each other.
    /// </summary>
    Task<T> ExecuteWithResourceLockAsync<T>(
        string resourceId, Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}
