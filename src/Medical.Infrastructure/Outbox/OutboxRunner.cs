using System.Diagnostics;
using System.Text.Json;
using Medical.Application.Abstractions.Messaging;
using Medical.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Outbox;

/// <summary>
/// One pass over the outbox: lease a batch of due messages with a single statement (safe for concurrent runners and
/// instances), handle each in its own DI scope, then record the outcome only while the lease is still this runner's.
/// Handling stops <see cref="OutboxOptions.LeaseSafetyMargin"/> before the lease ends: a running handler is cancelled
/// and unstarted messages are handed back, so no message is handled while another runner may reclaim it.
/// </summary>
internal sealed partial class OutboxRunner(
    IServiceScopeFactory scopeFactory,
    OutboxMessageTypes messageTypes,
    OutboxTelemetry telemetry,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxRunner> logger) : IOutboxRunner
{
    private const string UnknownTypeCode = "outbox.unknown-type";
    private const string InvalidPayloadCode = "outbox.invalid-payload";
    private const string HandlerExceptionCode = "outbox.handler-exception";
    private const string LeaseExpiredCode = "outbox.lease-expired";
    private const double MaxBackoffMinutes = 60;

    // Values of the medical.outcome tag.
    private const string ProcessedOutcome = "processed";
    private const string SkippedOutcome = "skipped";
    private const string RetriedOutcome = "retried";
    private const string FailedOutcome = "failed";

    public async Task<int> RunOnceAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var leaseEnd = now + settings.LeaseDuration;
        var handlingDeadline = leaseEnd - settings.LeaseSafetyMargin;

        var claimed = await ClaimAsync(now, leaseEnd, settings.BatchSize, cancellationToken);
        for (var index = 0; index < claimed.Count; index++)
        {
            if (timeProvider.GetUtcNow() >= handlingDeadline)
            {
                // Too little lease left to start another message safely: hand the rest back at once.
                await ReleaseAsync(claimed.Skip(index).ToList(), cancellationToken);
                break;
            }

            await ProcessAsync(claimed[index], settings, handlingDeadline, cancellationToken);
        }

        await RecordBacklogAsync(cancellationToken);
        return claimed.Count;
    }

    public async Task<int> CleanupAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow().AddDays(-options.Value.RetentionDays);

        await using var scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Where(message => (message.Status == OutboxStatus.Processed || message.Status == OutboxStatus.Skipped)
                && message.ProcessedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>1, 2, 4, 8 ... minutes after the given attempt, at most one hour; no jitter.</summary>
    internal static TimeSpan Backoff(int attempts) =>
        TimeSpan.FromMinutes(Math.Min(Math.Pow(2, Math.Max(attempts, 1) - 1), MaxBackoffMinutes));

    /// <summary>
    /// Leases due messages and expired leases. UPDLOCK + READPAST let concurrent runners skip each other's rows
    /// instead of waiting; the update and its OUTPUT are one atomic statement.
    /// </summary>
    private async Task<List<OutboxMessageRow>> ClaimAsync(
        DateTimeOffset now, DateTimeOffset leaseEnd, int batchSize, CancellationToken cancellationToken)
    {
        const byte pending = (byte)OutboxStatus.Pending;
        const byte processing = (byte)OutboxStatus.Processing;

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedicalDbContext>();
        return await db.Database.SqlQuery<OutboxMessageRow>($"""
            WITH due AS (
                SELECT TOP ({batchSize}) *
                FROM OutboxMessages WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE (Status = {pending} AND NotBefore <= {now}) OR (Status = {processing} AND LockedUntil < {now})
                ORDER BY NotBefore)
            UPDATE due SET Status = {processing}, LockedUntil = {leaseEnd}, Attempts = Attempts + 1
            OUTPUT inserted.Id, inserted.Type, inserted.Payload, inserted.Attempts;
            """).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Returns claimed but unstarted messages to Pending and gives back the attempt the claim counted. Conditional like
    /// <see cref="CompleteAsync"/>, so a message another runner has reclaimed meanwhile is left alone.
    /// </summary>
    private async Task ReleaseAsync(List<OutboxMessageRow> messages, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedicalDbContext>();
        foreach (var message in messages)
        {
            await db.OutboxMessages
                .Where(row => row.Id == message.Id && row.Status == OutboxStatus.Processing && row.Attempts == message.Attempts)
                .ExecuteUpdateAsync(
                    set => set
                        .SetProperty(row => row.Status, OutboxStatus.Pending)
                        .SetProperty(row => row.LockedUntil, (DateTimeOffset?)null)
                        .SetProperty(row => row.Attempts, message.Attempts - 1),
                    cancellationToken);
        }

        LogReleased(logger, messages.Count);
    }

    private async Task ProcessAsync(
        OutboxMessageRow message, OutboxOptions settings, DateTimeOffset handlingDeadline, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        using var activity = OutboxTelemetry.ActivitySource.StartActivity("outbox.process");
        activity?.SetTag("medical.message_type", message.Type);
        activity?.SetTag("medical.attempt", message.Attempts);

        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await HandleAsync(message, scope.ServiceProvider, handlingDeadline, cancellationToken);
        var outcome = await CompleteAsync(message, result, settings, scope.ServiceProvider.GetRequiredService<MedicalDbContext>());

        telemetry.RecordProcessed(message.Type, outcome, timeProvider.GetElapsedTime(started));
        activity?.SetTag("medical.outcome", outcome);
        if (outcome is FailedOutcome)
        {
            activity?.SetStatus(ActivityStatusCode.Error, result.Code);
        }
    }

    private async Task<OutboxResult> HandleAsync(
        OutboxMessageRow message, IServiceProvider services, DateTimeOffset handlingDeadline, CancellationToken cancellationToken)
    {
        if (!messageTypes.TryGetMessageType(message.Type, out var messageType))
        {
            return OutboxResult.Fail(UnknownTypeCode);
        }

        object? payload;
        try
        {
            payload = JsonSerializer.Deserialize(message.Payload, messageType, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            payload = null;
        }

        if (payload is null)
        {
            return OutboxResult.Fail(InvalidPayloadCode);
        }

        var context = services.GetRequiredService<OutboxContext>();
        context.MessageId = message.Id;
        context.Attempt = message.Attempts;

        // The handler is cancelled when the host stops or when the lease is about to run out, whichever comes first.
        var remaining = handlingDeadline - timeProvider.GetUtcNow();
        using var lease = new CancellationTokenSource(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero, timeProvider);
        using var handling = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lease.Token);
        try
        {
            return await messageTypes.DispatchAsync(payload, services, handling.Token);
        }
        catch (OperationCanceledException) when (lease.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // Recorded before the lease ends, so no other runner can have reclaimed the message yet.
            LogLeaseExpired(logger, message.Id, message.Type, message.Attempts);
            return OutboxResult.Retry(LeaseExpiredCode);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Background-task boundary: a failing handler must not stop the processor. Only the exception type is
            // logged and stored, since its message may carry addresses or other personal data.
            var exceptionType = exception.GetType().FullName ?? exception.GetType().Name;
            LogHandlerThrew(logger, message.Id, message.Type, message.Attempts, exceptionType);
            return OutboxResult.Retry($"{HandlerExceptionCode}:{exceptionType}");
        }
    }

    /// <summary>Records the outcome and returns its metric tag.</summary>
    private async Task<string> CompleteAsync(OutboxMessageRow message, OutboxResult result, OutboxOptions settings, MedicalDbContext db)
    {
        var (status, outcome) = result.Outcome switch
        {
            OutboxOutcome.Processed => (OutboxStatus.Processed, ProcessedOutcome),
            OutboxOutcome.Skipped => (OutboxStatus.Skipped, SkippedOutcome),
            OutboxOutcome.RetryLater when message.Attempts < settings.MaxAttempts => (OutboxStatus.Pending, RetriedOutcome),
            OutboxOutcome.RetryLater or OutboxOutcome.Failed => (OutboxStatus.Failed, FailedOutcome),
            _ => throw new ArgumentOutOfRangeException(nameof(result), result.Outcome, "Unknown outbox outcome.")
        };
        var now = timeProvider.GetUtcNow();
        var error = result.Code is { Length: > OutboxMessage.MaxLastErrorLength } code ? code[..OutboxMessage.MaxLastErrorLength] : result.Code;

        // Only while the lease is still ours: a runner that overran its lease must not overwrite the outcome of the
        // runner that reclaimed the message (the reclaim incremented Attempts).
        var leased = db.OutboxMessages.Where(row =>
            row.Id == message.Id && row.Status == OutboxStatus.Processing && row.Attempts == message.Attempts);

        // Not cancellable: the handler's side effect (an e-mail) may already have happened, so record it even during
        // shutdown rather than leave the message to be handled again after the lease expires.
        var updated = await leased.ExecuteUpdateAsync(
            set =>
            {
                set.SetProperty(row => row.Status, status)
                    .SetProperty(row => row.LockedUntil, (DateTimeOffset?)null)
                    .SetProperty(row => row.LastError, error);
                if (status == OutboxStatus.Pending)
                {
                    set.SetProperty(row => row.NotBefore, now + Backoff(message.Attempts));
                }
                else
                {
                    set.SetProperty(row => row.ProcessedAt, (DateTimeOffset?)now);
                }
            },
            CancellationToken.None);

        if (updated == 0)
        {
            LogLeaseLost(logger, message.Id, message.Type, message.Attempts);
        }
        else if (outcome is RetriedOutcome)
        {
            LogRetrying(logger, message.Id, message.Type, message.Attempts, error);
        }
        else if (outcome is FailedOutcome)
        {
            LogFailed(logger, message.Id, message.Type, message.Attempts, error);
        }
        else
        {
            LogClosed(logger, message.Id, message.Type, message.Attempts, outcome);
        }

        return outcome;
    }

    /// <summary>Feeds the backlog gauges once per pass, so metric collection never queries the database.</summary>
    private async Task RecordBacklogAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        await using var scope = scopeFactory.CreateAsyncScope();
        var due = scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Where(message => message.Status == OutboxStatus.Pending && message.NotBefore <= now);
        var count = await due.CountAsync(cancellationToken);
        var oldest = count == 0 ? null : await due.MinAsync(message => (DateTimeOffset?)message.NotBefore, cancellationToken);

        telemetry.RecordBacklog(count, oldest is { } notBefore ? now - notBefore : TimeSpan.Zero);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Outbox message {MessageId} of type {MessageType} {Outcome} at attempt {Attempt}")]
    private static partial void LogClosed(ILogger logger, Guid messageId, string messageType, int attempt, string outcome);

    [LoggerMessage(Level = LogLevel.Information, Message = "Outbox message {MessageId} of type {MessageType} will be retried after attempt {Attempt}: {ErrorCode}")]
    private static partial void LogRetrying(ILogger logger, Guid messageId, string messageType, int attempt, string? errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {MessageId} of type {MessageType} failed at attempt {Attempt}: {ErrorCode}")]
    private static partial void LogFailed(ILogger logger, Guid messageId, string messageType, int attempt, string? errorCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox handler for message {MessageId} of type {MessageType} threw {ExceptionType} at attempt {Attempt}")]
    private static partial void LogHandlerThrew(ILogger logger, Guid messageId, string messageType, int attempt, string exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox handler for message {MessageId} of type {MessageType} was cancelled at attempt {Attempt}: its lease was about to expire")]
    private static partial void LogLeaseExpired(ILogger logger, Guid messageId, string messageType, int attempt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Outbox released {MessageCount} claimed messages it had no lease time left to handle")]
    private static partial void LogReleased(ILogger logger, int messageCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {MessageId} of type {MessageType} was reclaimed by another runner before attempt {Attempt} was recorded")]
    private static partial void LogLeaseLost(ILogger logger, Guid messageId, string messageType, int attempt);
}
