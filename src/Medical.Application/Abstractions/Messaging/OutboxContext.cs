namespace Medical.Application.Abstractions.Messaging;

/// <summary>
/// The outbox message being handled in the current scope. The outbox runner fills it before it calls the handler,
/// so a handler can derive idempotency keys (such as an e-mail Message-Id) from <see cref="MessageId"/>.
/// </summary>
public sealed class OutboxContext
{
    public Guid MessageId { get; set; }

    /// <summary>1 on the first attempt.</summary>
    public int Attempt { get; set; }
}
