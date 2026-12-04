using System.Globalization;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>
/// The outbox against a real table in a database of its own (<see cref="OutboxDatabase"/>). Each test runs on its own
/// host with a fake clock and <see cref="RecordingPingHandler"/>; rows of earlier tests stay, so every assertion filters
/// by the test's own ids.
/// </summary>
public sealed class OutboxRunnerTests(MedicalApiFactory factory, OutboxDatabase database) : IClassFixture<OutboxDatabase>
{
    private readonly PingLedger ledger = new();
    private readonly FakeTimeProvider time = new(TimeProvider.System.GetUtcNow());

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Enqueue_WithoutSaveChanges_PersistsNothing()
    {
        await using var host = CreateHost();
        var ping = new TestPing(Guid.NewGuid());

        await using (var scope = host.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IOutbox>().Enqueue(ping);
        }

        Assert.Null(await FindAsync(host, ping));
    }

    [Fact]
    public async Task RunOnce_DueMessage_CallsHandlerAndMarksProcessed()
    {
        await using var host = CreateHost();
        var ping = await EnqueueAsync(host);

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Processed, message.Status);
        Assert.Equal(time.GetUtcNow(), message.ProcessedAt);
        Assert.Equal(1, message.Attempts);
        Assert.Null(message.LockedUntil);
        Assert.Equal(new PingCall(ping.Id, message.Id, 1), Assert.Single(ledger.CallsFor(ping.Id)));
    }

    [Fact]
    public async Task RunOnce_NotBeforeInFuture_LeavesMessagePending()
    {
        await using var host = CreateHost();
        var ping = await EnqueueAsync(host, notBefore: time.GetUtcNow().AddHours(1));

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.Equal(0, message.Attempts);
        Assert.Empty(ledger.CallsFor(ping.Id));
    }

    [Fact]
    public async Task RunOnce_HandlerSkips_MarksSkippedWithCode()
    {
        await using var host = CreateHost();
        var ping = new TestPing(Guid.NewGuid());
        ledger.Plan(ping.Id, () => OutboxResult.Skip("tests.not-needed"));
        await EnqueueAsync(host, ping);

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Skipped, message.Status);
        Assert.Equal("tests.not-needed", message.LastError);
        Assert.Equal(time.GetUtcNow(), message.ProcessedAt);
    }

    [Fact]
    public async Task RunOnce_HandlerAsksRetry_ReschedulesWithBackoff()
    {
        await using var host = CreateHost();
        var ping = new TestPing(Guid.NewGuid());
        ledger.Plan(ping.Id, () => OutboxResult.Retry("tests.unavailable"));
        await EnqueueAsync(host, ping);

        await RunUntilIdleAsync(host);
        var afterFirst = await GetAsync(host, ping);
        time.Advance(TimeSpan.FromMinutes(1));
        await RunUntilIdleAsync(host);
        var afterSecond = await GetAsync(host, ping);

        Assert.Equal(
            (OutboxStatus.Pending, 1, time.GetUtcNow(), (DateTimeOffset?)null, "tests.unavailable"),
            (afterFirst.Status, afterFirst.Attempts, afterFirst.NotBefore, afterFirst.LockedUntil, afterFirst.LastError));
        Assert.Equal(
            (OutboxStatus.Pending, 2, time.GetUtcNow().AddMinutes(2), (DateTimeOffset?)null, "tests.unavailable"),
            (afterSecond.Status, afterSecond.Attempts, afterSecond.NotBefore, afterSecond.LockedUntil, afterSecond.LastError));
    }

    [Fact]
    public async Task RunOnce_RetryAtMaxAttempts_MarksFailed()
    {
        await using var host = CreateHost();
        var maxAttempts = host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value.MaxAttempts;
        var ping = new TestPing(Guid.NewGuid());
        ledger.Plan(ping.Id, () => OutboxResult.Retry("tests.unavailable"));
        await EnqueueAsync(host, ping);
        var messageId = (await GetAsync(host, ping)).Id;
        await UpdateAsync(host, messageId, set => set.SetProperty(message => message.Attempts, maxAttempts - 1));

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Failed, message.Status);
        Assert.Equal(maxAttempts, message.Attempts);
        Assert.Equal("tests.unavailable", message.LastError);
    }

    [Fact]
    public async Task RunOnce_HandlerThrows_TreatsAsRetry()
    {
        await using var host = CreateHost();
        var ping = new TestPing(Guid.NewGuid());
        ledger.Plan(ping.Id, () => throw new InvalidOperationException("Handler bug."));
        await EnqueueAsync(host, ping);

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.Equal(1, message.Attempts);
        Assert.Equal(time.GetUtcNow().AddMinutes(1), message.NotBefore);
        Assert.Equal("outbox.handler-exception:System.InvalidOperationException", message.LastError);
    }

    [Fact]
    public async Task RunOnce_HandlerOutlivesLease_CancelsHandlerAndRetries()
    {
        await using var host = CreateHost();
        var settings = host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value;
        var runner = host.Services.GetRequiredService<IOutboxRunner>();
        await RunUntilIdleAsync(runner);
        var ping = new TestPing(Guid.NewGuid());
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ledger.Plan(ping.Id, async cancellationToken =>
        {
            started.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return OutboxResult.Processed;
        });
        await EnqueueAsync(host, ping);

        var pass = runner.RunOnceAsync(CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);
        time.Advance(settings.LeaseDuration - settings.LeaseSafetyMargin);
        await pass.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Pending, message.Status);
        Assert.Equal("outbox.lease-expired", message.LastError);
        Assert.Equal(1, message.Attempts);
        Assert.Null(message.LockedUntil);
        Assert.Equal(time.GetUtcNow().AddMinutes(1), message.NotBefore);
        Assert.Single(ledger.CallsFor(ping.Id));
    }

    [Fact]
    public async Task RunOnce_LeaseNearlySpent_ReleasesUnstartedMessages()
    {
        await using var host = CreateHost();
        var settings = host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value;
        var runner = host.Services.GetRequiredService<IOutboxRunner>();
        await RunUntilIdleAsync(runner);
        TestPing[] pings = [new(Guid.NewGuid()), new(Guid.NewGuid())];
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        foreach (var ping in pings)
        {
            // Whichever ping comes first ignores cancellation and finishes after the clock has moved on.
            ledger.Plan(ping.Id, async _ =>
            {
                started.TrySetResult();
                await finish.Task;
                return OutboxResult.Processed;
            });
        }

        await EnqueueAsync(host, pings);

        var pass = runner.RunOnceAsync(CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);
        time.Advance(settings.LeaseDuration - settings.LeaseSafetyMargin);
        finish.SetResult();
        await pass.WaitAsync(TimeSpan.FromSeconds(30), CancellationToken);

        var handled = Assert.Single(pings, ping => ledger.CallsFor(ping.Id).Count == 1);
        var unstarted = Assert.Single(pings, ping => ledger.CallsFor(ping.Id).Count == 0);
        Assert.Equal(OutboxStatus.Processed, (await GetAsync(host, handled)).Status);
        var released = await GetAsync(host, unstarted);
        Assert.Equal((OutboxStatus.Pending, 0, (DateTimeOffset?)null), (released.Status, released.Attempts, released.LockedUntil));
    }

    [Fact]
    public async Task RunOnce_UnknownMessageType_MarksFailed()
    {
        await using var host = CreateHost();
        var messageId = await InsertAsync(host, "tests.removed", time.GetUtcNow());

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, messageId);
        Assert.Equal(OutboxStatus.Failed, message.Status);
        Assert.Equal("outbox.unknown-type", message.LastError);
        Assert.Equal(1, message.Attempts);
    }

    [Fact]
    public async Task RunOnce_ExpiredLease_ReclaimsMessage()
    {
        await using var host = CreateHost();
        var ping = await EnqueueAsync(host);
        var messageId = (await GetAsync(host, ping)).Id;
        var expired = time.GetUtcNow().AddSeconds(-1);
        await UpdateAsync(host, messageId, set => set
            .SetProperty(message => message.Status, OutboxStatus.Processing)
            .SetProperty(message => message.Attempts, 1)
            .SetProperty(message => message.LockedUntil, expired));

        await RunUntilIdleAsync(host);

        var message = await GetAsync(host, ping);
        Assert.Equal(OutboxStatus.Processed, message.Status);
        Assert.Equal(2, message.Attempts);
        Assert.Equal(new PingCall(ping.Id, messageId, 2), Assert.Single(ledger.CallsFor(ping.Id)));
    }

    [Fact]
    public async Task RunOnce_TwoRunnersInParallel_EachMessageHandledOnce()
    {
        await using var first = CreateHost(batchSize: 5);
        await using var second = CreateHost(batchSize: 5);
        var runners = new[] { first, second }.Select(host => host.Services.GetRequiredService<IOutboxRunner>()).ToList();
        foreach (var runner in runners)
        {
            // Warm up (first query, JIT) so neither runner drains the batch alone while the other is still starting.
            await RunUntilIdleAsync(runner);
        }

        var pings = Enumerable.Range(0, 50).Select(_ => new TestPing(Guid.NewGuid())).ToList();
        await EnqueueAsync(first, pings);

        await Task.WhenAll(runners.Select(runner => Task.Run(() => RunUntilIdleAsync(runner), CancellationToken)));

        Assert.All(pings, ping => Assert.Single(ledger.CallsFor(ping.Id)));
    }

    [Fact]
    public async Task Cleanup_ProcessedOlderThanRetention_Deleted()
    {
        await using var host = CreateHost();
        var retentionDays = host.Services.GetRequiredService<IOptions<OutboxOptions>>().Value.RetentionDays;
        var old = time.GetUtcNow().AddDays(-retentionDays - 1);
        var recent = time.GetUtcNow().AddDays(-1);
        var processedOld = await InsertClosedAsync(host, OutboxStatus.Processed, old);
        var skippedOld = await InsertClosedAsync(host, OutboxStatus.Skipped, old);
        var failedOld = await InsertClosedAsync(host, OutboxStatus.Failed, old);
        var processedRecent = await InsertClosedAsync(host, OutboxStatus.Processed, recent);

        await host.Services.GetRequiredService<IOutboxRunner>().CleanupAsync(CancellationToken);

        Guid[] ids = [processedOld, skippedOld, failedOld, processedRecent];
        await using var scope = host.Services.CreateAsyncScope();
        var remaining = await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Where(message => ids.Contains(message.Id))
            .Select(message => message.Id)
            .ToListAsync(CancellationToken);
        Assert.Equal(new HashSet<Guid> { failedOld, processedRecent }, remaining.ToHashSet());
    }

    private WebApplicationFactory<Program> CreateHost(int? batchSize = null) =>
        factory.WithWebHostBuilder(builder =>
        {
            database.UseDatabase(builder);
            if (batchSize is { } size)
            {
                builder.UseSetting("Outbox:BatchSize", size.ToString(CultureInfo.InvariantCulture));
            }

            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(time);
                services.AddSingleton(ledger);
                services.AddOutboxHandlersFrom(typeof(TestPing).Assembly);
            });
        });

    private static Task RunUntilIdleAsync(WebApplicationFactory<Program> host) =>
        RunUntilIdleAsync(host.Services.GetRequiredService<IOutboxRunner>());

    /// <summary>Runs passes until nothing is due, so rows left by earlier tests cannot crowd this test's messages out of a batch.</summary>
    private static async Task RunUntilIdleAsync(IOutboxRunner runner)
    {
        for (var pass = 0; pass < 100; pass++)
        {
            if (await runner.RunOnceAsync(CancellationToken) == 0)
            {
                return;
            }
        }

        Assert.Fail("The outbox did not become idle within 100 passes.");
    }

    private static async Task<TestPing> EnqueueAsync(WebApplicationFactory<Program> host, DateTimeOffset? notBefore = null)
    {
        var ping = new TestPing(Guid.NewGuid());
        await EnqueueAsync(host, [ping], notBefore);
        return ping;
    }

    private static Task EnqueueAsync(WebApplicationFactory<Program> host, TestPing ping) => EnqueueAsync(host, [ping]);

    private static async Task EnqueueAsync(WebApplicationFactory<Program> host, IEnumerable<TestPing> pings, DateTimeOffset? notBefore = null)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();
        foreach (var ping in pings)
        {
            outbox.Enqueue(ping, notBefore);
        }

        var saved = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken);
        Assert.True(saved.IsSuccess);
    }

    /// <summary>A raw row, for message types no handler knows.</summary>
    private static async Task<Guid> InsertAsync(WebApplicationFactory<Program> host, string type, DateTimeOffset notBefore)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var id = Guid.CreateVersion7();
        scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Add(new OutboxMessage(id, type, "{}", notBefore, notBefore));
        var saved = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken);
        Assert.True(saved.IsSuccess);
        return id;
    }

    private async Task<Guid> InsertClosedAsync(WebApplicationFactory<Program> host, OutboxStatus status, DateTimeOffset processedAt)
    {
        // Not due before the status changes, so no runner picks it up in between.
        var id = await InsertAsync(host, "tests.cleanup", time.GetUtcNow().AddDays(1));
        await UpdateAsync(host, id, set => set
            .SetProperty(message => message.Status, status)
            .SetProperty(message => message.ProcessedAt, processedAt));
        return id;
    }

    private static async Task UpdateAsync(
        WebApplicationFactory<Program> host, Guid messageId, Action<UpdateSettersBuilder<OutboxMessage>> setters)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Where(message => message.Id == messageId)
            .ExecuteUpdateAsync(setters, CancellationToken);
    }

    private static async Task<OutboxMessage?> FindAsync(WebApplicationFactory<Program> host, TestPing ping)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var pingId = ping.Id.ToString();
        return await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .SingleOrDefaultAsync(message => message.Type == TestPing.Name && message.Payload.Contains(pingId), CancellationToken);
    }

    private static async Task<OutboxMessage> GetAsync(WebApplicationFactory<Program> host, TestPing ping) =>
        await FindAsync(host, ping) ?? throw new InvalidOperationException($"No outbox message for ping {ping.Id}.");

    private static async Task<OutboxMessage> GetAsync(WebApplicationFactory<Program> host, Guid messageId)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .SingleAsync(message => message.Id == messageId, CancellationToken);
    }
}
