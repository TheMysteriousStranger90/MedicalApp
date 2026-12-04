using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;
using Medical.Domain.Schedules;
using Medical.Infrastructure.Identity;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence.Converters;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence;

/// <summary>
/// The single database of MedicalApp: clinical aggregates, the ASP.NET Core Identity tables, the outbox and the Data
/// Protection keys.
/// </summary>
public sealed class MedicalDbContext(DbContextOptions<MedicalDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Schedule> Schedules => Set<Schedule>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    /// <summary>The key ring that protects Identity tokens (e-mail confirmation), shared by all instances.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MedicalDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<UserId>().HaveConversion<UserIdConverter>();
        configurationBuilder.Properties<DoctorId>().HaveConversion<DoctorIdConverter>();
        configurationBuilder.Properties<PatientId>().HaveConversion<PatientIdConverter>();
        configurationBuilder.Properties<ScheduleId>().HaveConversion<ScheduleIdConverter>();
        configurationBuilder.Properties<TimeSlotId>().HaveConversion<TimeSlotIdConverter>();
        configurationBuilder.Properties<AppointmentId>().HaveConversion<AppointmentIdConverter>();
        configurationBuilder.Properties<MedicalRecordId>().HaveConversion<MedicalRecordIdConverter>();
        configurationBuilder.Properties<LabResultId>().HaveConversion<LabResultIdConverter>();
    }
}
