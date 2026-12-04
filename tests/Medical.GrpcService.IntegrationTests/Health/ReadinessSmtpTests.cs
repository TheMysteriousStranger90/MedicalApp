using System.Net;
using Medical.Application.Abstractions.Notifications;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.GrpcService.IntegrationTests.Notifications;
using Medical.Infrastructure.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Medical.GrpcService.IntegrationTests.Health;

public sealed class ReadinessSmtpTests(MedicalApiFactory factory)
{
    // A catalog of its own: this host runs the real outbox processor, which claims due rows table-wide and would
    // otherwise consume the messages of tests that share the suite's database.
    private const string DatabaseName = "MedicalSmtpDownTests";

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
            builder.UseSetting("Email:Host", "127.0.0.1");
            builder.UseSetting("Email:Port", closedPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
            builder.UseSetting("Email:Security", "None");

            // The real SMTP sender, not the suite's recorder: the mail server must really be unreachable.
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender, SmtpEmailSender>();
            });
        });
        using var client = host.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
