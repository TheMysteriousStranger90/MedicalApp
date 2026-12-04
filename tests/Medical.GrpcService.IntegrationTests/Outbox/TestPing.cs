using Medical.Application.Abstractions.Messaging;

namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>An outbox message that exists only in the tests; <see cref="Id"/> tells the tests' messages apart.</summary>
[OutboxMessageType(Name)]
public sealed record TestPing(Guid Id) : IOutboxMessage
{
    public const string Name = "tests.ping";
}
