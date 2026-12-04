using Medical.Domain.Doctors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(doctor => doctor.Id);
        builder.Property(doctor => doctor.Id).ValueGeneratedNever();
        builder.Ignore(doctor => doctor.DomainEvents);

        // One profile per account. The FK to AspNetUsers is added by the migration: EF Core 10 cannot relate the
        // strongly typed UserId to the Guid key of Identity.
        builder.HasIndex(doctor => doctor.UserId).IsUnique();

        builder.Property(doctor => doctor.FullName).HasMaxLength(Doctor.MaxFullNameLength).IsRequired();
        builder.Property(doctor => doctor.Specialization).HasMaxLength(Doctor.MaxSpecializationLength).IsRequired();
        builder.Property(doctor => doctor.LicenseNumber).HasMaxLength(Doctor.MaxLicenseNumberLength).IsRequired();
        builder.Property(doctor => doctor.Education).HasMaxLength(Doctor.MaxDetailsLength);
        builder.Property(doctor => doctor.Experience).HasMaxLength(Doctor.MaxDetailsLength);
        builder.ComplexProperty(doctor => doctor.ConsultationFee, fee =>
        {
            fee.Property(money => money.Amount).HasColumnName("ConsultationFee").HasPrecision(18, 2);
            fee.Property(money => money.Currency).HasColumnName("ConsultationFeeCurrency").HasMaxLength(3).IsFixedLength();
        });

        builder.HasIndex(doctor => doctor.LicenseNumber).IsUnique();
        builder.HasIndex(doctor => new { doctor.Specialization, doctor.FullName });
    }
}
