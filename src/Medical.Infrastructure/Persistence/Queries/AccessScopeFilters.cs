using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Appointments;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Infrastructure.Persistence.Queries;

/// <summary>Applies <see cref="AccessScope"/> in SQL, so rows outside it are never read.</summary>
internal static class AccessScopeFilters
{
    public static IQueryable<Appointment> VisibleAppointments(this MedicalDbContext db, AccessScope scope)
    {
        if (scope.IsAdministrator)
        {
            return db.Appointments;
        }

        var doctorId = scope.DoctorId;
        var patientId = scope.PatientId;
        return db.Appointments.Where(appointment =>
            (doctorId != null && appointment.DoctorId == doctorId) || (patientId != null && appointment.PatientId == patientId));
    }

    public static IQueryable<Patient> VisiblePatients(this MedicalDbContext db, AccessScope scope)
    {
        if (scope.IsAdministrator)
        {
            return db.Patients;
        }

        var doctorId = scope.DoctorId;
        var patientId = scope.PatientId;
        return db.Patients.Where(patient =>
            (patientId != null && patient.Id == patientId)
            || (doctorId != null && db.Appointments.Any(appointment => appointment.PatientId == patient.Id && appointment.DoctorId == doctorId)));
    }

    public static IQueryable<MedicalRecord> VisibleMedicalRecords(this MedicalDbContext db, AccessScope scope)
    {
        if (scope.IsAdministrator)
        {
            return db.MedicalRecords;
        }

        var doctorId = scope.DoctorId;
        var patientId = scope.PatientId;
        return db.MedicalRecords.Where(record =>
            (patientId != null && record.PatientId == patientId)
            || (doctorId != null && (record.DoctorId == doctorId
                || db.Appointments.Any(appointment => appointment.PatientId == record.PatientId && appointment.DoctorId == doctorId))));
    }
}
