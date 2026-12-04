using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Abstractions.Authentication;

/// <summary>The caller of the current request, as established by the transport layer.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The account of the caller; throws when the caller is anonymous.</summary>
    UserId UserId { get; }

    DoctorId? DoctorId { get; }

    PatientId? PatientId { get; }

    bool IsInRole(string role);
}
