using FluentValidation;

namespace Medical.Application.Features.Appointments.CompleteAppointment;

internal sealed class CompleteAppointmentCommandValidator : AbstractValidator<CompleteAppointmentCommand>
{
    public CompleteAppointmentCommandValidator()
    {
        RuleFor(command => command.AppointmentId).NotEmpty();
        RuleFor(command => command.Diagnosis).NotEmpty();
        RuleFor(command => command.Treatment).NotEmpty();
    }
}
