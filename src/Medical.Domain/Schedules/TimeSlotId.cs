namespace Medical.Domain.Schedules;

public readonly record struct TimeSlotId(Guid Value)
{
    public static TimeSlotId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
