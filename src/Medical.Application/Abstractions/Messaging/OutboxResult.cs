namespace Medical.Application.Abstractions.Messaging;

/// <summary>The outcome of an outbox handler and, unless processed, a stable error code (no personal data).</summary>
public sealed record OutboxResult(OutboxOutcome Outcome, string? Code)
{
    public static OutboxResult Processed { get; } = new(OutboxOutcome.Processed, null);

    public static OutboxResult Skip(string code) => new(OutboxOutcome.Skipped, code);

    public static OutboxResult Retry(string code) => new(OutboxOutcome.RetryLater, code);

    public static OutboxResult Fail(string code) => new(OutboxOutcome.Failed, code);
}
