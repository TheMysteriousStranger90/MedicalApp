namespace Medical.Infrastructure.Outbox;

/// <summary>Stored as <c>tinyint</c>; the numbers are used by the claim statement and must never change.</summary>
public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Skipped = 3,
    Failed = 4
}
