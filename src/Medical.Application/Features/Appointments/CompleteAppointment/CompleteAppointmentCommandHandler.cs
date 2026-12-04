using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.Appointments.CompleteAppointment;

internal sealed class CompleteAppointmentCommandHandler(
    IAppointmentRepository appointments,
    IMedicalRecordRepository medicalRecords,
    IAppointmentQueries appointmentQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<CompleteAppointmentCommand, CompleteAppointmentResult>
{
    public async Task<Result<CompleteAppointmentResult>> Handle(CompleteAppointmentCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.DoctorId is not { } doctorId)
        {
            return ApplicationErrors.PermissionDenied;
        }

        var appointment = await appointments.GetByIdAsync(new AppointmentId(command.AppointmentId), cancellationToken);
        if (appointment is null || appointment.DoctorId != doctorId)
        {
            return AppointmentErrors.NotFound;
        }

        var findings = new ClinicalFindings(command.Diagnosis, command.Treatment, command.Prescriptions, command.Notes);
        var record = appointment.Complete(doctorId, findings, calendar.Now);
        if (record.IsFailure)
        {
            return record.Error;
        }

        medicalRecords.Add(record.Value);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        var dto = await appointmentQueries.LoadAsync(appointment.Id, currentUser, cancellationToken);
        return dto.IsSuccess ? new CompleteAppointmentResult(dto.Value, record.Value.Id.Value) : dto.Error;
    }
}
