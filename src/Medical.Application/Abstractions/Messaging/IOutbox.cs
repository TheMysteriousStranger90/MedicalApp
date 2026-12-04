namespace Medical.Application.Abstractions.Messaging;

/// <summary>
/// Adds messages to the transactional outbox. Nothing is written until <c>IUnitOfWork.SaveChangesAsync</c> commits
/// them together with the aggregates of the same request.
/// </summary>
public interface IOutbox
{
    /// <summary>Queues <paramref name="message"/>; it is not handled before <paramref name="notBefore"/> (default: now).</summary>
    void Enqueue<TMessage>(TMessage message, DateTimeOffset? notBefore = null)
        where TMessage : class, IOutboxMessage;
}
