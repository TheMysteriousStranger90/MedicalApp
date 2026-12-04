using System.Collections.Concurrent;
using Medical.Application.Abstractions.Messaging;

namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>
/// Shared by the <see cref="RecordingPingHandler"/> instances of a test host (singleton): the planned answer per ping
/// and every call, thread-safe.
/// </summary>
public sealed class PingLedger
{
    private readonly ConcurrentDictionary<Guid, Func<CancellationToken, Task<OutboxResult>>> answers = new();
    private readonly ConcurrentQueue<PingCall> calls = new();

    /// <summary>What the handler does for <paramref name="pingId"/>; without a plan it answers Processed.</summary>
    public void Plan(Guid pingId, Func<OutboxResult> answer) => answers[pingId] = _ => Task.FromResult(answer());

    /// <summary>An answer that takes time; it gets the cancellation token the runner passed to the handler.</summary>
    public void Plan(Guid pingId, Func<CancellationToken, Task<OutboxResult>> answer) => answers[pingId] = answer;

    public IReadOnlyList<PingCall> CallsFor(Guid pingId) => [.. calls.Where(call => call.PingId == pingId)];

    internal Task<OutboxResult> AnswerAsync(PingCall call, CancellationToken cancellationToken)
    {
        calls.Enqueue(call);
        return answers.TryGetValue(call.PingId, out var answer) ? answer(cancellationToken) : Task.FromResult(OutboxResult.Processed);
    }
}
