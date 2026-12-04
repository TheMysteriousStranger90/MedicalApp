namespace Medical.Infrastructure.Outbox;

/// <summary>
/// A row of the transactional outbox. Written by <see cref="EfOutbox"/> in the same <c>SaveChanges</c> as the
/// aggregates; claimed, leased and closed by <see cref="OutboxRunner"/> with set-based statements.
/// </summary>
public sealed class OutboxMessage
{
    public const int MaxTypeLength = 200;
    public const int MaxLastErrorLength = 500;

    public OutboxMessage(Guid id, string type, string payload, DateTimeOffset createdAt, DateTimeOffset notBefore)
    {
        Id = id;
        Type = type;
        Payload = payload;
        CreatedAt = createdAt;
        NotBefore = notBefore;
        Status = OutboxStatus.Pending;
    }

    public Guid Id { get; private set; }

    /// <summary>The stable name from <c>OutboxMessageTypeAttribute</c>, not the CLR type name.</summary>
    public string Type { get; private set; }

    /// <summary>The message as JSON (web defaults).</summary>
    public string Payload { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset NotBefore { get; private set; }

    public OutboxStatus Status { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>End of the lease of the runner that claimed the message; an expired lease can be claimed again.</summary>
    public DateTimeOffset? LockedUntil { get; private set; }

    /// <summary>When the message was closed (processed, skipped or failed).</summary>
    public DateTimeOffset? ProcessedAt { get; private set; }

    /// <summary>The last error code, never personal data.</summary>
    public string? LastError { get; private set; }
}
