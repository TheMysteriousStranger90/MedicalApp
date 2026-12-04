using Medical.Domain.Doctors;
using Medical.Domain.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> builder)
    {
        builder.ToTable("Schedules");
        builder.HasKey(schedule => schedule.Id);
        builder.Property(schedule => schedule.Id).ValueGeneratedNever();
        builder.Ignore(schedule => schedule.DomainEvents);

        builder.HasOne<Doctor>().WithMany().HasForeignKey(schedule => schedule.DoctorId).OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(schedule => schedule.Hours, hours =>
        {
            hours.Property(window => window.Start).HasColumnName("StartTime");
            hours.Property(window => window.End).HasColumnName("EndTime");
        });
        builder.ComplexProperty(schedule => schedule.Validity, validity =>
        {
            validity.Property(period => period.From).HasColumnName("ValidFrom");
            validity.Property(period => period.To).HasColumnName("ValidTo");
        });
        builder.Property(schedule => schedule.Notes).HasMaxLength(Schedule.MaxNotesLength);

        builder.HasMany(schedule => schedule.Slots).WithOne().HasForeignKey("ScheduleId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(schedule => schedule.Slots).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
