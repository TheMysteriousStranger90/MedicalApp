using System.Security.Cryptography;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>
/// Runs Medical.GrpcService in memory against a real SQL Server in a container. Startup applies the migrations
/// and seeds the demo accounts, doctors and schedules (Mondays and Wednesdays, 09:00-13:00 UTC).
/// </summary>
public sealed class MedicalApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync(TestContext.Current.CancellationToken);

        // Building the host runs migrations and seeding once for the whole assembly.
        _ = Services;
    }

    /// <summary>A call invoker that sends <paramref name="accessToken"/> as bearer token, or nothing when it is null.</summary>
    public CallInvoker CreateInvoker(string? accessToken = null)
    {
        var channel = GrpcChannel.ForAddress(Server.BaseAddress, new GrpcChannelOptions { HttpHandler = Server.CreateHandler() });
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
        var connectionString = new SqlConnectionStringBuilder(database.GetConnectionString())
        {
            InitialCatalog = "MedicalIntegrationTests"
        }.ConnectionString;

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:Issuer", "https://medical.tests");
        builder.UseSetting("Jwt:Audience", "https://medical.tests");
        builder.UseSetting("Jwt:SigningKey", signingKey);
        builder.UseSetting("Clinic:TimeZoneId", "UTC");
        builder.UseSetting("Clinic:SlotHorizonDays", "21");
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Database:SeedDemoData", "true");
    }
}
