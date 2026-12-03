using System.Security.Cryptography;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>
/// Runs Medical.GrpcService in memory against a real SQL Server in a container.
/// Startup applies the migrations and seeds the demo accounts (see <see cref="SeedAccounts"/>).
/// </summary>
public sealed class MedicalApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Issuer = "https://medical.tests";
    public const string Audience = "https://medical.tests";

    private readonly MsSqlContainer database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string SigningKey { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync(TestContext.Current.CancellationToken);

        // Building the host runs migrations and seeding once for the whole assembly.
        _ = Services;
    }

    public GrpcChannel CreateGrpcChannel() =>
        GrpcChannel.ForAddress(Server.BaseAddress, new GrpcChannelOptions { HttpHandler = Server.CreateHandler() });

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
        builder.UseSetting("Token:Key", SigningKey);
        builder.UseSetting("Token:Issuer", Issuer);
        builder.UseSetting("Token:Audience", Audience);
    }
}
