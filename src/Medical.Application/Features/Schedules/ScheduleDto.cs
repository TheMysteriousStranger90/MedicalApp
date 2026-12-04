using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules;

public sealed record ScheduleDto(
    Guid Id,
    Guid DoctorId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    bool IsAvailable,
    DateOnly ValidFrom,
    DateOnly? ValidTo,
    string? Notes)
{
    public static ScheduleDto From(Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        return new ScheduleDto(
            schedule.Id.Value,
            schedule.DoctorId.Value,
            schedule.DayOfWeek,
            schedule.Hours.Start,
            schedule.Hours.End,
            schedule.SlotDurationMinutes,
            schedule.IsAvailable,
            schedule.Validity.From,
            schedule.Validity.To,
            schedule.Notes);
    }
}
