using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(patient => patient.Id);
        builder.Property(patient => patient.Id).ValueGeneratedNever();
        builder.Ignore(patient => patient.DomainEvents);

        // One profile per account. The FK to AspNetUsers is added by the migration: EF Core 10 cannot relate the
        // strongly typed UserId to the Guid key of Identity.
        builder.HasIndex(patient => patient.UserId).IsUnique();

        builder.Property(patient => patient.FullName).HasMaxLength(Patient.MaxFullNameLength).IsRequired();
        builder.Property(patient => patient.Phone).HasMaxLength(Patient.MaxPhoneLength).IsRequired();
        builder.Property(patient => patient.Address).HasMaxLength(Patient.MaxAddressLength).IsRequired();
        builder.Property(patient => patient.EmergencyContact).HasMaxLength(Patient.MaxDetailsLength);
        builder.Property(patient => patient.BloodGroup).HasMaxLength(Patient.MaxDetailsLength);
        builder.Property(patient => patient.Allergies).HasMaxLength(Patient.MaxDetailsLength);
        builder.Property(patient => patient.ChronicConditions).HasMaxLength(Patient.MaxDetailsLength);

        builder.HasIndex(patient => new { patient.FullName, patient.Id });
    }
}
