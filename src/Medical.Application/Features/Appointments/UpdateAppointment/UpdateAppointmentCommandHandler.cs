using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments.UpdateAppointment;

internal sealed class UpdateAppointmentCommandHandler(
    IAppointmentRepository appointments,
    IAppointmentQueries appointmentQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<UpdateAppointmentCommand, AppointmentDto>
{
    public async Task<Result<AppointmentDto>> Handle(UpdateAppointmentCommand command, CancellationToken cancellationToken)
    {
        var appointment = await appointments.GetByIdAsync(new AppointmentId(command.AppointmentId), cancellationToken);
        if (appointment is null || !currentUser.CanSee(appointment))
        {
            return AppointmentErrors.NotFound;
        }

        if (command.Symptoms is not null)
        {
            if (!currentUser.IsPatientOf(appointment) && !currentUser.IsAdministrator())
            {
                return ApplicationErrors.PermissionDenied;
            }

            var changed = appointment.ChangeSymptoms(command.Symptoms);
            if (changed.IsFailure)
            {
                return changed.Error;
            }
        }

        if (command.Notes is not null)
        {
            if (!currentUser.IsDoctorOf(appointment) && !currentUser.IsAdministrator())
            {
                return ApplicationErrors.PermissionDenied;
            }

            var changed = appointment.ChangeNotes(command.Notes);
            if (changed.IsFailure)
            {
                return changed.Error;
            }
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? saved.Error : await appointmentQueries.LoadAsync(appointment.Id, currentUser, cancellationToken);
    }
}
