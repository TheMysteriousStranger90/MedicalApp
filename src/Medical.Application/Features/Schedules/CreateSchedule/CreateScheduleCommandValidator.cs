using FluentValidation;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.CreateSchedule;

internal sealed class CreateScheduleCommandValidator : AbstractValidator<CreateScheduleCommand>
{
    public CreateScheduleCommandValidator()
    {
        RuleFor(command => command.DayOfWeek).IsInEnum();
        RuleFor(command => command.EndTime).GreaterThan(command => command.StartTime);
        RuleFor(command => command.SlotDurationMinutes)
            .InclusiveBetween(Schedule.MinSlotDurationMinutes, Schedule.MaxSlotDurationMinutes);
        RuleFor(command => command.ValidTo)
            .GreaterThanOrEqualTo(command => command.ValidFrom)
            .When(command => command.ValidFrom is not null && command.ValidTo is not null);
    }
}
