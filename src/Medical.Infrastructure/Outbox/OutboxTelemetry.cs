using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Medical.Infrastructure.Outbox;

/// <summary>
/// Traces and metrics of the outbox. Tags stay low-cardinality: the stable message type and the outcome
/// (processed, skipped, retried, failed), never ids or addresses.
/// </summary>
public sealed class OutboxTelemetry
{
    public const string Name = "Medical.Outbox";

    internal static readonly ActivitySource ActivitySource = new(Name);

    private readonly Counter<long> processed;
    private readonly Histogram<double> duration;
    private long dueMessages;
    private double oldestDueAgeSeconds;

    public OutboxTelemetry(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);

        var meter = meterFactory.Create(Name);
        processed = meter.CreateCounter<long>(
            "medical.outbox.messages.processed", "{message}", "Outbox messages handled, by message type and outcome.");
        duration = meter.CreateHistogram<double>(
            "medical.outbox.processing.duration",
            "s",
            "Time to handle one outbox message and record its outcome.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30] });

        // Updated by the runner after each pass, so collecting metrics never queries the database.
        meter.CreateObservableGauge(
            "medical.outbox.pending",
            () => Interlocked.Read(ref dueMessages),
            "{message}",
            "Outbox messages that are due and waiting, as of the last pass.");
        meter.CreateObservableGauge(
            "medical.outbox.oldest_due_age",
            () => Volatile.Read(ref oldestDueAgeSeconds),
            "s",
            "How long the oldest due outbox message has been waiting, as of the last pass.");
    }

    internal void RecordProcessed(string messageType, string outcome, TimeSpan elapsed)
    {
        var tags = new TagList { { "medical.message_type", messageType }, { "medical.outcome", outcome } };
        processed.Add(1, tags);
        duration.Record(elapsed.TotalSeconds, tags);
    }

    internal void RecordBacklog(long due, TimeSpan oldestDueAge)
    {
        Interlocked.Exchange(ref dueMessages, due);
        Volatile.Write(ref oldestDueAgeSeconds, oldestDueAge.TotalSeconds);
    }
}
