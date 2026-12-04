using System.Globalization;
using System.Net;
using System.Reflection;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Features.Notifications.EmailConfirmation;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.GrpcService.IntegrationTests.Notifications;
using Medical.Infrastructure.Notifications;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Medical.GrpcService.IntegrationTests.Health;

public sealed class ReadinessSmtpTests(MedicalApiFactory factory)
{
    // A catalog of its own: this host runs the real outbox processor, which claims due rows table-wide and would
    // otherwise consume the messages of tests that share the suite's database.
    private const string DatabaseName = "MedicalSmtpDownTests";

    private static readonly TimeSpan RetryTimeout = TimeSpan.FromSeconds(60);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadinessProbe_SmtpDown_StaysHealthy()
    {
        var closedPort = SmtpEmailSenderTests.UnusedPort();
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", factory.ConnectionStringFor(DatabaseName));
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("Database:SeedDemoData", "false");
            builder.UseSetting("Outbox:Enabled", "true");
            builder.UseSetting("Outbox:PollInterval", "00:00:00.200");
            builder.UseSetting("Email:Host", "127.0.0.1");
            builder.UseSetting("Email:Port", closedPort.ToString(CultureInfo.InvariantCulture));
            builder.UseSetting("Email:Security", "None");

            // The real SMTP sender, not the suite's recorder: the mail server must really be unreachable.
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender, SmtpEmailSender>();
            });
        });
        using var client = host.CreateClient();

        // Registration queues a real confirmation e-mail; the processor tries to send it and fails.
        var registered = await RegisterPatientAsync(host);
        var message = await WaitForRetryAsync(host, registered.UserId);
        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), CancellationToken);

        Assert.Equal((OutboxStatus.Pending, NotificationErrors.SmtpUnavailable.Code), (message.Status, message.LastError));
        Assert.True(message.Attempts >= 1);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<AccessToken> RegisterPatientAsync(WebApplicationFactory<Program> host)
    {
        var auth = new AuthService.AuthServiceClient(MedicalApiFactory.CreateInvoker(host));
        var response = await auth.RegisterPatientAsync(
            new RegisterPatientRequest
            {
                Email = TestAccounts.NewPatientEmail(),
                Password = "Patient123!",
                FullName = "Test Patient",
                DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
                Gender = Gender.Female,
                Phone = "555-0100",
                Address = "1 Test Street"
            },
            cancellationToken: CancellationToken);
        return response.AccessToken;
    }

    /// <summary>Waits until the user's confirmation e-mail has failed at least once and is waiting for a retry.</summary>
    private static async Task<OutboxMessage> WaitForRetryAsync(WebApplicationFactory<Program> host, string userId)
    {
        var type = typeof(EmailConfirmationRequested).GetCustomAttribute<OutboxMessageTypeAttribute>()!.Name;
        var deadline = TimeProvider.System.GetUtcNow() + RetryTimeout;
        while (true)
        {
            await using (var scope = host.Services.CreateAsyncScope())
            {
                var message = await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages.AsNoTracking()
                    .SingleOrDefaultAsync(row => row.Type == type && row.Payload.Contains(userId), CancellationToken);
                if (message is { Status: OutboxStatus.Pending, Attempts: >= 1, LastError: not null })
                {
                    return message;
                }
            }

            if (TimeProvider.System.GetUtcNow() >= deadline)
            {
                Assert.Fail("The confirmation e-mail was not retried in time.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200), CancellationToken);
        }
    }
}
