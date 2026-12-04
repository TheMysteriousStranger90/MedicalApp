using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Abstractions.Identity;

public interface ITokenService
{
    AccessToken Issue(AuthenticatedUser user, DoctorId? doctorId, PatientId? patientId);
}
