using FluentValidation;

namespace Medical.Application.Features.Schedules.ListAvailableTimeSlots;

internal sealed class ListAvailableTimeSlotsQueryValidator : AbstractValidator<ListAvailableTimeSlotsQuery>
{
    public const int MaxDays = 31;

    public ListAvailableTimeSlotsQueryValidator()
    {
        RuleFor(query => query.DoctorId).NotEmpty();
        RuleFor(query => query.To).GreaterThanOrEqualTo(query => query.From);
        RuleFor(query => query.To)
            .Must((query, to) => to.DayNumber - query.From.DayNumber < MaxDays)
            .WithMessage($"The range can cover at most {MaxDays} days.");
    }
}
