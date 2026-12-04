using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Abstractions.Authentication;

/// <summary>
/// Which clinical data the caller may see: administrators everything, doctors their own patients
/// and appointments, patients only their own data. Queries apply it; rows outside it are "not found".
/// </summary>
public sealed record AccessScope(bool IsAdministrator, DoctorId? DoctorId, PatientId? PatientId)
{
    public static AccessScope For(ICurrentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new AccessScope(user.IsInRole(Roles.Administrator), user.DoctorId, user.PatientId);
    }
}
