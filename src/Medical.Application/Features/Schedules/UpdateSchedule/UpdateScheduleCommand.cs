using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.UpdateSchedule;

/// <summary>Only the values that are not null are changed. An empty <paramref name="Notes"/> clears the notes.</summary>
[RequireRoles(Roles.Doctor, Roles.Administrator)]
public sealed record UpdateScheduleCommand(
    Guid ScheduleId,
    DayOfWeek? DayOfWeek,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    int? SlotDurationMinutes,
    bool? IsAvailable,
    string? Notes) : ICommand<ScheduleDto>
{
    public bool ChangesPattern => DayOfWeek is not null || StartTime is not null || EndTime is not null || SlotDurationMinutes is not null;
}
