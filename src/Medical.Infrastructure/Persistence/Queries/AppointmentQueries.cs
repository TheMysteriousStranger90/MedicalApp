using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Application.Features.Appointments;
using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal sealed class AppointmentQueries(MedicalDbContext db) : IAppointmentQueries
{
    public async Task<AppointmentDto?> GetAsync(AppointmentId id, AccessScope scope, CancellationToken cancellationToken)
    {
        var row = await Rows(db.VisibleAppointments(scope).Where(appointment => appointment.Id == id)).SingleOrDefaultAsync(cancellationToken);
        return row?.ToDto();
    }

    public async Task<Result<Page<AppointmentDto>>> ListAsync(
        AppointmentFilter filter, AccessScope scope, PageRequest page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var appointments = db.VisibleAppointments(scope);
        if (filter.Status is { } status)
        {
            appointments = appointments.Where(appointment => appointment.Status == status);
        }

        if (filter.From is { } from)
        {
            appointments = appointments.Where(appointment => appointment.StartsAt >= from);
        }

        if (filter.To is { } to)
        {
            appointments = appointments.Where(appointment => appointment.StartsAt < to);
        }

        var rows = await Rows(appointments)
            .OrderBy(row => row.Appointment.StartsAt)
            .ThenBy(row => row.Appointment.Id)
            .ToPageAsync(page, cancellationToken);
        return rows.Map(row => row.ToDto());
    }

    private IQueryable<AppointmentRow> Rows(IQueryable<Appointment> appointments) =>
        from appointment in appointments
        join doctor in db.Doctors on appointment.DoctorId equals doctor.Id
        join patient in db.Patients on appointment.PatientId equals patient.Id
        select new AppointmentRow { Appointment = appointment, DoctorName = doctor.FullName, PatientName = patient.FullName };

    // Member-init (not a constructor) so EF can still translate ordering and paging composed after the projection.
    private sealed class AppointmentRow
    {
        public required Appointment Appointment { get; init; }

        public required string DoctorName { get; init; }

        public required string PatientName { get; init; }

        public AppointmentDto ToDto() => new(
            Appointment.Id.Value,
            Appointment.DoctorId.Value,
            DoctorName,
            Appointment.PatientId.Value,
            PatientName,
            Appointment.StartsAt,
            Appointment.EndsAt,
            Appointment.Status,
            Appointment.Symptoms,
            Appointment.Notes,
            Appointment.Fee.Amount,
            Appointment.Fee.Currency,
            Appointment.IsPaid,
            Appointment.CancellationReason,
            Appointment.MedicalRecordId?.Value,
            Appointment.CreatedAt);
    }
}
