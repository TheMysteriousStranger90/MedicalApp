using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.DeleteSchedule;

internal sealed class DeleteScheduleCommandHandler(
    IScheduleRepository schedules,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<DeleteScheduleCommand>
{
    public async Task<Result> Handle(DeleteScheduleCommand command, CancellationToken cancellationToken)
    {
        var schedule = await schedules.GetByIdAsync(new ScheduleId(command.ScheduleId), cancellationToken);
        if (schedule is null || !currentUser.CanManage(schedule.DoctorId))
        {
            return ScheduleErrors.NotFound;
        }

        var removable = schedule.EnsureCanBeRemoved(calendar.Now);
        if (removable.IsFailure)
        {
            return removable;
        }

        schedules.Remove(schedule);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
