namespace Medical.Application.Abstractions.Messaging;

/// <summary>
/// Handles one outbox message type in the background, in its own DI scope and outside the MediatR pipeline
/// (there is no calling user). Expected failures are returned as an <see cref="OutboxResult"/>, never thrown.
/// </summary>
public interface IOutboxMessageHandler<in TMessage>
    where TMessage : IOutboxMessage
{
    Task<OutboxResult> HandleAsync(TMessage message, CancellationToken cancellationToken);
}
