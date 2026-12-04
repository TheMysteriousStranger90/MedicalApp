using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Domain.Schedules;

/// <summary>A bookable interval of a schedule. Changed only through its <see cref="Schedule"/>.</summary>
public sealed class TimeSlot : Entity<TimeSlotId>
{
    private TimeSlot(TimeSlotId id, TimeRange range)
        : base(id)
    {
        StartsAt = range.Start;
        EndsAt = range.End;
    }

    // For EF Core materialization.
    private TimeSlot()
        : base(default)
    {
    }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public TimeRange Range => TimeRange.FromTrusted(StartsAt, EndsAt);

    /// <summary>The appointment occupying the slot; null while the slot is free.</summary>
    public AppointmentId? AppointmentId { get; private set; }

    public bool IsBooked => AppointmentId is not null;

    internal static TimeSlot Create(TimeRange range) => new(TimeSlotId.New(), range);

    internal void Book(AppointmentId appointmentId) => AppointmentId = appointmentId;

    internal void Release() => AppointmentId = null;
}
