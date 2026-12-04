using Medical.Domain.Appointments;
using Medical.Domain.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class TimeSlotConfiguration : IEntityTypeConfiguration<TimeSlot>
{
    public void Configure(EntityTypeBuilder<TimeSlot> builder)
    {
        builder.ToTable("TimeSlots");
        builder.HasKey(slot => slot.Id);
        builder.Property(slot => slot.Id).ValueGeneratedNever();
        builder.Ignore(slot => slot.Range);
        builder.Ignore(slot => slot.IsBooked);

        // Two requests booking the same slot: the second UPDATE finds a changed version and fails.
        builder.Property<byte[]>("Version").IsRowVersion();

        // One-to-one: a slot holds at most one appointment and an appointment occupies at most one slot.
        builder.HasOne<Appointment>().WithOne().HasForeignKey<TimeSlot>(slot => slot.AppointmentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex("ScheduleId", nameof(TimeSlot.StartsAt));
    }
}
