using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(appointment => appointment.Id);
        builder.Property(appointment => appointment.Id).ValueGeneratedNever();
        builder.Ignore(appointment => appointment.DomainEvents);
        builder.Ignore(appointment => appointment.Period);
        builder.Property<byte[]>("Version").IsRowVersion();

        builder.HasOne<Doctor>().WithMany().HasForeignKey(appointment => appointment.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Patient>().WithMany().HasForeignKey(appointment => appointment.PatientId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(appointment => appointment.Symptoms).HasMaxLength(Appointment.MaxSymptomsLength);
        builder.Property(appointment => appointment.Notes).HasMaxLength(Appointment.MaxNotesLength);
        builder.Property(appointment => appointment.CancellationReason).HasMaxLength(Appointment.MaxCancellationReasonLength);
        builder.Property(appointment => appointment.CancelledBy).HasConversion<byte>();
        builder.ComplexProperty(appointment => appointment.Fee, fee =>
        {
            fee.Property(money => money.Amount).HasColumnName("Fee").HasPrecision(18, 2);
            fee.Property(money => money.Currency).HasColumnName("FeeCurrency").HasMaxLength(3).IsFixedLength();
        });

        builder.HasIndex(appointment => new { appointment.DoctorId, appointment.StartsAt });
        builder.HasIndex(appointment => new { appointment.PatientId, appointment.StartsAt });
    }
}
