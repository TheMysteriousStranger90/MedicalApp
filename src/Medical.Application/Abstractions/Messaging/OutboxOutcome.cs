namespace Medical.Application.Abstractions.Messaging;

/// <summary>How handling an outbox message ended.</summary>
public enum OutboxOutcome
{
    /// <summary>Done; the message is closed.</summary>
    Processed,

    /// <summary>Nothing to do any more (for example the appointment was cancelled); the message is closed.</summary>
    Skipped,

    /// <summary>A transient failure; the message is tried again after a backoff, up to the attempt limit.</summary>
    RetryLater,

    /// <summary>A permanent failure; the message is kept as failed and not tried again.</summary>
    Failed
}
