using Medical.Application.Abstractions.Messaging;

namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>Records each <see cref="TestPing"/> in the <see cref="PingLedger"/> and answers what the test planned.</summary>
internal sealed class RecordingPingHandler(PingLedger ledger, OutboxContext context) : IOutboxMessageHandler<TestPing>
{
    public Task<OutboxResult> HandleAsync(TestPing message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        return ledger.AnswerAsync(new PingCall(message.Id, context.MessageId, context.Attempt), cancellationToken);
    }
}
