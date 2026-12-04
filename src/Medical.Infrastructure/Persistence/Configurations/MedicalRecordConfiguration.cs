using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class MedicalRecordConfiguration : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> builder)
    {
        builder.ToTable("MedicalRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Id).ValueGeneratedNever();
        builder.Ignore(record => record.DomainEvents);

        builder.HasOne<Patient>().WithMany().HasForeignKey(record => record.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(record => record.DoctorId).OnDelete(DeleteBehavior.Restrict);

        // A completed appointment produces exactly one record.
        builder.HasOne<Appointment>().WithOne().HasForeignKey<MedicalRecord>(record => record.AppointmentId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(record => record.Diagnosis).HasMaxLength(MedicalRecord.MaxClinicalTextLength).IsRequired();
        builder.Property(record => record.Treatment).HasMaxLength(MedicalRecord.MaxClinicalTextLength).IsRequired();
        builder.Property(record => record.Prescriptions).HasMaxLength(MedicalRecord.MaxClinicalTextLength);
        builder.Property(record => record.Notes).HasMaxLength(MedicalRecord.MaxClinicalTextLength);

        builder.HasMany(record => record.LabResults).WithOne().HasForeignKey("MedicalRecordId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(record => record.LabResults).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(record => new { record.PatientId, record.CreatedAt });
    }
}
