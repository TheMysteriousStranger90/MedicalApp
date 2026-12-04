using FluentValidation;

namespace Medical.Application.Features.Appointments.BookAppointment;

internal sealed class BookAppointmentCommandValidator : AbstractValidator<BookAppointmentCommand>
{
    public BookAppointmentCommandValidator() => RuleFor(command => command.TimeSlotId).NotEmpty();
}
