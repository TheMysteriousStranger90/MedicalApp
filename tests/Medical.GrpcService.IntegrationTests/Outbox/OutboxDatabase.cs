using Medical.GrpcService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>
/// A database of its own for the outbox tests on the suite's SQL Server container. The runner claims due rows
/// table-wide, so sharing the suite's database would let these tests and other tests consume each other's messages.
/// Migrated once, by a host built here before any test host; test hosts neither migrate nor seed.
/// </summary>
public sealed class OutboxDatabase(MedicalApiFactory factory) : IAsyncLifetime
{
    private const string DatabaseName = "MedicalOutboxTests";

    public async ValueTask InitializeAsync()
    {
        await using var migrator = factory.WithWebHostBuilder(builder =>
        {
            UseDatabase(builder);
            builder.UseSetting("Database:MigrateOnStartup", "true");
        });

        // Building the host runs the database initializer: migrations and the fixed roles.
        _ = migrator.Services;
    }

    /// <summary>Points a test host at this database, without migrating or seeding at startup.</summary>
    public void UseDatabase(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSetting("ConnectionStrings:DefaultConnection", factory.ConnectionStringFor(DatabaseName));
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Database:SeedDemoData", "false");
        builder.UseSetting("Outbox:Enabled", "false");
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
