using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Outbox;

/// <summary>
/// Drains the outbox in the background: a full batch is followed by the next one at once, otherwise the loop waits
/// <see cref="OutboxOptions.PollInterval"/>. Cleans up closed messages once an hour. Registered only when
/// <see cref="OutboxOptions.Enabled"/>; several instances may run side by side (claims are leased).
/// </summary>
internal sealed partial class OutboxProcessor(
    IOutboxRunner runner,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var nextCleanup = timeProvider.GetUtcNow();

        while (!stoppingToken.IsCancellationRequested)
        {
            var claimed = 0;
            try
            {
                if (timeProvider.GetUtcNow() >= nextCleanup)
                {
                    nextCleanup = timeProvider.GetUtcNow() + CleanupInterval;
                    var deleted = await runner.CleanupAsync(stoppingToken);
                    LogCleanedUp(logger, deleted);
                }

                claimed = await runner.RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Background-task boundary: the database may be unavailable for a while; try again after the pause.
                LogPassFailed(logger, exception);
            }

            if (claimed < settings.BatchSize)
            {
                try
                {
                    await Task.Delay(settings.PollInterval, timeProvider, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Outbox cleanup deleted {DeletedCount} closed messages")]
    private static partial void LogCleanedUp(ILogger logger, int deletedCount);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox pass failed; retrying after the poll interval")]
    private static partial void LogPassFailed(ILogger logger, Exception exception);
}
