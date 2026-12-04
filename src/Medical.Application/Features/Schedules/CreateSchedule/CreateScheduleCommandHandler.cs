using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.CreateSchedule;

internal sealed class CreateScheduleCommandHandler(
    IScheduleRepository schedules,
    IDoctorRepository doctors,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<CreateScheduleCommand, ScheduleDto>
{
    public async Task<Result<ScheduleDto>> Handle(CreateScheduleCommand command, CancellationToken cancellationToken)
    {
        DoctorId? doctorId = currentUser.DoctorId
            ?? (currentUser.IsInRole(Roles.Administrator) && command.DoctorId is { } requested ? new DoctorId(requested) : null);
        if (doctorId is not { } ownerId)
        {
            return ScheduleRequestErrors.DoctorRequired;
        }

        if (await doctors.GetByIdAsync(ownerId, cancellationToken) is null)
        {
            return DoctorErrors.NotFound;
        }

        var hours = DailyTimeWindow.Create(command.StartTime, command.EndTime);
        if (hours.IsFailure)
        {
            return hours.Error;
        }

        var validity = ValidityPeriod.Create(command.ValidFrom ?? calendar.Today, command.ValidTo);
        if (validity.IsFailure)
        {
            return validity.Error;
        }

        var created = Schedule.Create(ownerId, command.DayOfWeek, hours.Value, command.SlotDurationMinutes, validity.Value, command.Notes);
        if (created.IsFailure)
        {
            return created.Error;
        }

        var schedule = created.Value;
        var existing = await schedules.ListByDoctorAsync(ownerId, cancellationToken);
        if (existing.Any(schedule.ConflictsWith))
        {
            return ScheduleErrors.Overlapping;
        }

        schedule.GenerateSlots(calendar.Now, calendar.SlotHorizonEnd, calendar.TimeZone);
        schedules.Add(schedule);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? ScheduleDto.From(schedule) : saved.Error;
    }
}
