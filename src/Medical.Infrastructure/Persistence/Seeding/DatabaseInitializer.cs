using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Persistence.Seeding;

/// <summary>Prepares the database at startup: optional migrations, the fixed roles and optional demo data.</summary>
public sealed partial class DatabaseInitializer(
    MedicalDbContext db,
    RoleManager<ApplicationRole> roleManager,
    DemoDataSeeder demoDataSeeder,
    IOptions<DatabaseOptions> options,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly string[] RoleNames = [Roles.Administrator, Roles.Doctor, Roles.Patient];

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (settings.MigrateOnStartup)
        {
            await db.Database.MigrateAsync(cancellationToken);
            LogMigrated(logger);
        }

        foreach (var roleName in RoleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new ApplicationRole(roleName)));
            }
        }

        if (settings.SeedDemoData)
        {
            await demoDataSeeder.SeedAsync(cancellationToken);
        }
    }

    internal static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Seeding failed: " + string.Join("; ", result.Errors.Select(error => error.Description)));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied")]
    private static partial void LogMigrated(ILogger logger);
}
