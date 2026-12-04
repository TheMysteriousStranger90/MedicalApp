namespace Medical.Infrastructure.Persistence.Seeding;

/// <summary>Bound from the "Database" section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending migrations at startup. Development and tests only; production runs the migration bundle.</summary>
    public bool MigrateOnStartup { get; set; }

    /// <summary>Create demo accounts, doctors, patients and schedules. Never enable outside development and tests.</summary>
    public bool SeedDemoData { get; set; }
}
