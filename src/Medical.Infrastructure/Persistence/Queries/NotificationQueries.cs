using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

/// <summary>
/// The appointment as e-mails may show it. Projects only the columns an e-mail needs: symptoms, notes and the medical
/// record's contents are never read.
/// </summary>
internal sealed class NotificationQueries(MedicalDbContext db) : INotificationQueries
{
    public async Task<AppointmentNotificationData?> GetAppointmentAsync(AppointmentId id, CancellationToken cancellationToken)
    {
        var row = await (
                from appointment in db.Appointments.AsNoTracking()
                join doctor in db.Doctors.AsNoTracking() on appointment.DoctorId equals doctor.Id
                join patient in db.Patients.AsNoTracking() on appointment.PatientId equals patient.Id
                where appointment.Id == id
                select new
                {
                    appointment.Id,
                    appointment.Status,
                    appointment.StartsAt,
                    appointment.EndsAt,
                    DoctorName = doctor.FullName,
                    doctor.Specialization,
                    DoctorUserId = doctor.UserId,
                    PatientName = patient.FullName,
                    PatientUserId = patient.UserId,
                    appointment.CancelledBy,
                    appointment.CancellationReason,
                    appointment.MedicalRecordId
                })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new AppointmentNotificationData(
                row.Id.Value,
                row.Status,
                row.StartsAt,
                row.EndsAt,
                row.DoctorName,
                row.Specialization,
                row.DoctorUserId,
                row.PatientName,
                row.PatientUserId,
                row.CancelledBy,
                row.CancellationReason,
                row.MedicalRecordId?.Value);
    }
}
