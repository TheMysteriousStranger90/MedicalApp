using System.Security.Cryptography;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.Net.Client;
using Medical.Application.Abstractions.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>
/// Runs Medical.GrpcService in memory against a real SQL Server in a container. Startup applies the migrations
/// and seeds the demo accounts, doctors and schedules (Mondays and Wednesdays, 09:00-13:00 UTC).
/// </summary>
public sealed class MedicalApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU28-ubuntu-22.04").Build();

    private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync(TestContext.Current.CancellationToken);

        // Building the host runs migrations and seeding once for the whole assembly.
        _ = Services;
    }

    /// <summary>
    /// A connection string for another database on the same SQL Server container, for tests that must not share the
    /// suite's database. The database is created by the first host that migrates it.
    /// </summary>
    public string ConnectionStringFor(string database) =>
        new SqlConnectionStringBuilder(this.database.GetConnectionString()) { InitialCatalog = database }.ConnectionString;

    /// <summary>A call invoker that sends <paramref name="accessToken"/> as bearer token, or nothing when it is null.</summary>
    public CallInvoker CreateInvoker(string? accessToken = null) => CreateInvoker(this, accessToken);

    /// <summary>Same as <see cref="CreateInvoker(string?)"/> for a host derived with <c>WithWebHostBuilder</c>.</summary>
    public static CallInvoker CreateInvoker(WebApplicationFactory<Program> host, string? accessToken = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        var channel = GrpcChannel.ForAddress(host.Server.BaseAddress, new GrpcChannelOptions { HttpHandler = host.Server.CreateHandler() });
        return accessToken is null
            ? channel.CreateCallInvoker()
            : channel.Intercept(metadata =>
            {
                metadata.Add("Authorization", $"Bearer {accessToken}");
                return metadata;
            });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionStringFor("MedicalIntegrationTests"));
        builder.UseSetting("Jwt:Issuer", "https://medical.tests");
        builder.UseSetting("Jwt:Audience", "https://medical.tests");
        builder.UseSetting("Jwt:SigningKey", signingKey);
        builder.UseSetting("Clinic:TimeZoneId", "UTC");
        builder.UseSetting("Clinic:SlotHorizonDays", "21");
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Database:SeedDemoData", "true");
        builder.UseSetting("Management:RequireHost", string.Empty);

        // Tests call IOutboxRunner themselves; a background processor would race them for the shared table.
        builder.UseSetting("Outbox:Enabled", "false");

        // No test sends real mail; every host shares the one recorder (see RecordingEmailSender).
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(RecordingEmailSender.Instance);
        });

        // The whole suite shares one client "IP"; dedicated tests lower these limits on their own host.
        builder.UseSetting("RateLimiting:AuthPermitLimit", "100000");
        builder.UseSetting("RateLimiting:GeneralTokenLimit", "100000");
        builder.UseSetting("RateLimiting:GeneralTokensPerPeriod", "100000");
    }
}
