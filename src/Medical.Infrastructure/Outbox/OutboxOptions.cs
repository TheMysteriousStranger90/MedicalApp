namespace Medical.Infrastructure.Outbox;

/// <summary>Bound from the "Outbox" section.</summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    /// <summary>Run the background processor in this instance. Tests switch it off and call <see cref="IOutboxRunner"/>.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Pause between polls when the last batch was not full.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Messages claimed per pass.</summary>
    public int BatchSize { get; set; } = 20;

    /// <summary>How long a claimed message belongs to its runner before another runner may claim it again.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Handling stops this long before the lease ends: a running handler is cancelled (and retried later) and the
    /// unstarted rest of the batch is handed back, so a reclaiming runner never overlaps a handler still at work.
    /// Must be shorter than <see cref="LeaseDuration"/>; the margin also covers recording the outcome.
    /// </summary>
    public TimeSpan LeaseSafetyMargin { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// A message still asking for a retry at this attempt is marked failed. With the backoff capped at one hour, 30
    /// attempts span about a day, so a mail server outage of that length loses no e-mail.
    /// </summary>
    public int MaxAttempts { get; set; } = 30;

    /// <summary>Processed and skipped messages are deleted after this many days; failed ones are kept.</summary>
    public int RetentionDays { get; set; } = 7;
}
