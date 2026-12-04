using System.Collections.Concurrent;
using Medical.Application.Abstractions.Notifications;
using Medical.Domain.Common;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>
/// Replaces the SMTP sender in every test host. There is ONE instance for the whole test assembly
/// (<see cref="Instance"/>), so a message processed by any host's outbox runner lands in the same recorder; tests
/// pick their messages by recipient address with <see cref="SentTo"/> and give themselves a recipient of their own.
/// </summary>
public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> sent = new();
    private readonly ConcurrentDictionary<string, Error> failures = new(StringComparer.OrdinalIgnoreCase);

    public static RecordingEmailSender Instance { get; } = new();

    /// <summary>Every message that was sent successfully, in order, for all recipients.</summary>
    public IReadOnlyCollection<EmailMessage> Sent => sent;

    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        if (failures.TryGetValue(message.To, out var failure))
        {
            return Task.FromResult<Result>(failure);
        }

        sent.Enqueue(message);
        return Task.FromResult(Result.Success());
    }

    /// <summary>The messages sent to <paramref name="address"/>, oldest first.</summary>
    public IReadOnlyList<EmailMessage> SentTo(string address) =>
        [.. sent.Where(message => string.Equals(message.To, address, StringComparison.OrdinalIgnoreCase))];

    /// <summary>
    /// Makes sends to <paramref name="address"/> return <paramref name="error"/> (or succeed again when it is null).
    /// Scoped to one address so it cannot leak into other tests; use an address that only the calling test uses.
    /// </summary>
    public void FailWith(string address, Error? error)
    {
        if (error is null)
        {
            failures.TryRemove(address, out _);
        }
        else
        {
            failures[address] = error;
        }
    }
}
