using System.Text.Json;
using Medical.Application.Abstractions.Messaging;
using Medical.Infrastructure.Persistence;

namespace Medical.Infrastructure.Outbox;

/// <summary>
/// Adds the message to the change tracker only: <c>UnitOfWork</c> saves it with the aggregates in one transaction,
/// so a message exists if and only if the change that caused it was committed.
/// </summary>
internal sealed class EfOutbox(MedicalDbContext db, TimeProvider timeProvider) : IOutbox
{
    public void Enqueue<TMessage>(TMessage message, DateTimeOffset? notBefore = null)
        where TMessage : class, IOutboxMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        var messageType = message.GetType();
        var name = OutboxMessageTypes.NameOf(messageType)
            ?? throw new InvalidOperationException($"Outbox message {messageType} has no [{nameof(OutboxMessageTypeAttribute)}] name.");
        var now = timeProvider.GetUtcNow();
        var payload = JsonSerializer.Serialize(message, messageType, JsonSerializerOptions.Web);

        db.OutboxMessages.Add(new OutboxMessage(Guid.CreateVersion7(now), name, payload, now, notBefore ?? now));
    }
}
