using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Tests.Fakes;

internal sealed class FakeOutbox : IOutbox
{
    public List<(IOutboxMessage Message, DateTimeOffset? NotBefore)> Enqueued { get; } = [];

    public IEnumerable<TMessage> OfType<TMessage>() => Enqueued.Select(entry => entry.Message).OfType<TMessage>();

    public void Enqueue<TMessage>(TMessage message, DateTimeOffset? notBefore = null)
        where TMessage : class, IOutboxMessage => Enqueued.Add((message, notBefore));
}
