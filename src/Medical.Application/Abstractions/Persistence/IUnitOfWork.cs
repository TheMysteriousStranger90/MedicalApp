using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Persistence;

/// <summary>Commits the changes of the current request atomically and dispatches the raised domain events.</summary>
public interface IUnitOfWork
{
    /// <summary>Saves all changes in one transaction. A concurrent change yields <see cref="ApplicationErrors.ConcurrencyConflict"/>.</summary>
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Runs an operation that saves more than once inside one retriable transaction; a failed result rolls it back.</summary>
    Task<Result<T>> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<Result<T>>> operation, CancellationToken cancellationToken);
}
