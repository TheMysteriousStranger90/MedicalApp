using Medical.Application.Abstractions.Notifications;
using Medical.Infrastructure.Outbox;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>
/// Drives the outbox of the shared catalog from tests. Every host shares the OutboxMessages table and
/// <see cref="RecordingEmailSender.Instance"/>, so another test's runner may deliver this test's message: wait for the
/// result (an e-mail to the test's own address, a closed row) instead of assuming this runner handled it.
/// </summary>
internal static class OutboxTestExtensions
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(100);

    /// <summary>Runs the main host's outbox until <paramref name="address"/> has received <paramref name="count"/> e-mails.</summary>
    public static async Task<IReadOnlyList<EmailMessage>> WaitForEmailsAsync(this MedicalApiFactory factory, string address, int count = 1)
    {
        await factory.RunOutboxUntilAsync(() => Task.FromResult(RecordingEmailSender.Instance.SentTo(address).Count >= count));
        return RecordingEmailSender.Instance.SentTo(address);
    }

    /// <summary>
    /// Runs the main host's outbox (system clock only, never a fake one) until <paramref name="condition"/> holds,
    /// failing the test after <paramref name="timeout"/> (10 seconds by default).
    /// </summary>
    public static async Task RunOutboxUntilAsync(this MedicalApiFactory factory, Func<Task<bool>> condition, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(condition);

        var runner = factory.Services.GetRequiredService<IOutboxRunner>();
        var deadline = TimeProvider.System.GetUtcNow() + (timeout ?? DefaultTimeout);
        while (true)
        {
            await runner.RunOnceAsync(TestContext.Current.CancellationToken);
            if (await condition())
            {
                return;
            }

            if (TimeProvider.System.GetUtcNow() >= deadline)
            {
                Assert.Fail("The outbox did not reach the expected state in time.");
            }

            await Task.Delay(PollDelay, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Runs the main host's outbox until nothing is due. Use before asserting that nothing was sent: a message this
    /// test enqueued has then been claimed (by this or another runner).
    /// </summary>
    public static async Task RunOutboxUntilIdleAsync(this MedicalApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var runner = factory.Services.GetRequiredService<IOutboxRunner>();
        for (var pass = 0; pass < 100; pass++)
        {
            if (await runner.RunOnceAsync(TestContext.Current.CancellationToken) == 0)
            {
                return;
            }
        }

        Assert.Fail("The outbox did not become idle within 100 passes.");
    }
}
