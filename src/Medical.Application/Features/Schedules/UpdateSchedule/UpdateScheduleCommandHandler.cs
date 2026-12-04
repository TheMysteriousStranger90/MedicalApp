using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.UpdateSchedule;

internal sealed class UpdateScheduleCommandHandler(
    IScheduleRepository schedules,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<UpdateScheduleCommand, ScheduleDto>
{
    public async Task<Result<ScheduleDto>> Handle(UpdateScheduleCommand command, CancellationToken cancellationToken)
    {
        var schedule = await schedules.GetByIdAsync(new ScheduleId(command.ScheduleId), cancellationToken);
        if (schedule is null || !currentUser.CanManage(schedule.DoctorId))
        {
            return ScheduleErrors.NotFound;
        }

        if (command.ChangesPattern)
        {
            var changed = await ChangePatternAsync(schedule, command, cancellationToken);
            if (changed.IsFailure)
            {
                return changed.Error;
            }
        }

        if (command.IsAvailable is { } isAvailable)
        {
            schedule.ChangeAvailability(isAvailable);
        }

        if (command.Notes is not null)
        {
            var notesChanged = schedule.ChangeNotes(command.Notes);
            if (notesChanged.IsFailure)
            {
                return notesChanged.Error;
            }
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? ScheduleDto.From(schedule) : saved.Error;
    }

    private async Task<Result> ChangePatternAsync(Schedule schedule, UpdateScheduleCommand command, CancellationToken cancellationToken)
    {
        var hours = DailyTimeWindow.Create(command.StartTime ?? schedule.Hours.Start, command.EndTime ?? schedule.Hours.End);
        if (hours.IsFailure)
        {
            return hours.Error;
        }

        var rescheduled = schedule.Reschedule(
            command.DayOfWeek ?? schedule.DayOfWeek,
            hours.Value,
            command.SlotDurationMinutes ?? schedule.SlotDurationMinutes,
            calendar.Now,
            calendar.SlotHorizonEnd,
            calendar.TimeZone);
        if (rescheduled.IsFailure)
        {
            return rescheduled;
        }

        // The changes are only saved when the new pattern does not collide with another schedule.
        var others = await schedules.ListByDoctorAsync(schedule.DoctorId, cancellationToken);
        return others.Any(schedule.ConflictsWith) ? ScheduleErrors.Overlapping : Result.Success();
    }
}
