using FluentValidation;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.UpdateSchedule;

internal sealed class UpdateScheduleCommandValidator : AbstractValidator<UpdateScheduleCommand>
{
    public UpdateScheduleCommandValidator()
    {
        RuleFor(command => command.ScheduleId).NotEmpty();
        RuleFor(command => command.DayOfWeek).IsInEnum().When(command => command.DayOfWeek is not null);
        RuleFor(command => command.SlotDurationMinutes)
            .InclusiveBetween(Schedule.MinSlotDurationMinutes, Schedule.MaxSlotDurationMinutes)
            .When(command => command.SlotDurationMinutes is not null);
    }
}
