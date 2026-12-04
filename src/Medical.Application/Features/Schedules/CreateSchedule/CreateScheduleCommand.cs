using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.CreateSchedule;

/// <param name="DoctorId">Administrators only; a doctor always creates their own schedule.</param>
/// <param name="ValidFrom">Defaults to today in the clinic's time zone.</param>
[RequireRoles(Roles.Doctor, Roles.Administrator)]
public sealed record CreateScheduleCommand(
    Guid? DoctorId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotDurationMinutes,
    DateOnly? ValidFrom,
    DateOnly? ValidTo,
    string? Notes) : ICommand<ScheduleDto>;
