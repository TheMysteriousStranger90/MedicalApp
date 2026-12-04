namespace Medical.Infrastructure.Outbox;

/// <summary>Processes the outbox. Used by the background processor and called directly by tests.</summary>
public interface IOutboxRunner
{
    /// <summary>Claims one batch of due messages, handles each in its own scope and returns how many were claimed.</summary>
    Task<int> RunOnceAsync(CancellationToken cancellationToken);

    /// <summary>Deletes processed and skipped messages older than the retention period and returns how many were deleted.</summary>
    Task<int> CleanupAsync(CancellationToken cancellationToken);
}
