using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments.CancelAppointment;

/// <summary>Cancels the appointment; <see cref="ReleaseSlotWhenAppointmentCancelled"/> frees its slot in the same transaction.</summary>
internal sealed class CancelAppointmentCommandHandler(
    IAppointmentRepository appointments,
    IAppointmentQueries appointmentQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<CancelAppointmentCommand, AppointmentDto>
{
    public async Task<Result<AppointmentDto>> Handle(CancelAppointmentCommand command, CancellationToken cancellationToken)
    {
        var appointment = await appointments.GetByIdAsync(new AppointmentId(command.AppointmentId), cancellationToken);
        if (appointment is null || !currentUser.CanSee(appointment))
        {
            return AppointmentErrors.NotFound;
        }

        var cancelledBy = currentUser.IsInRole(Roles.Patient) ? CancellationInitiator.Patient : CancellationInitiator.Clinic;
        var cancelled = appointment.Cancel(command.Reason, cancelledBy, calendar.Now);
        if (cancelled.IsFailure)
        {
            return cancelled.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? saved.Error : await appointmentQueries.LoadAsync(appointment.Id, currentUser, cancellationToken);
    }
}
