using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Appointments;

namespace Medical.Application.Features.Appointments;

internal static class AppointmentAccess
{
    public static bool IsAdministrator(this ICurrentUser user) => user.IsInRole(Roles.Administrator);

    public static bool IsPatientOf(this ICurrentUser user, Appointment appointment) => user.PatientId == appointment.PatientId;

    public static bool IsDoctorOf(this ICurrentUser user, Appointment appointment) => user.DoctorId == appointment.DoctorId;

    /// <summary>Other callers must not learn that the appointment exists.</summary>
    public static bool CanSee(this ICurrentUser user, Appointment appointment) =>
        user.IsAdministrator() || user.IsPatientOf(appointment) || user.IsDoctorOf(appointment);
}
