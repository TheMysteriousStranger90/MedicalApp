using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments.MarkAppointmentPaid;

internal sealed class MarkAppointmentPaidCommandHandler(
    IAppointmentRepository appointments,
    IAppointmentQueries appointmentQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<MarkAppointmentPaidCommand, AppointmentDto>
{
    public async Task<Result<AppointmentDto>> Handle(MarkAppointmentPaidCommand command, CancellationToken cancellationToken)
    {
        var appointment = await appointments.GetByIdAsync(new AppointmentId(command.AppointmentId), cancellationToken);
        if (appointment is null || !(currentUser.IsAdministrator() || currentUser.IsDoctorOf(appointment)))
        {
            return AppointmentErrors.NotFound;
        }

        var paid = appointment.MarkPaid();
        if (paid.IsFailure)
        {
            return paid.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? saved.Error : await appointmentQueries.LoadAsync(appointment.Id, currentUser, cancellationToken);
    }
}
