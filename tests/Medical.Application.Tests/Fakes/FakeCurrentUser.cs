using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Tests.Fakes;

internal sealed class FakeCurrentUser : ICurrentUser
{
    private readonly HashSet<string> roles;

    private FakeCurrentUser(bool isAuthenticated, IEnumerable<string> roles, DoctorId? doctorId = null, PatientId? patientId = null)
    {
        IsAuthenticated = isAuthenticated;
        this.roles = [.. roles];
        DoctorId = doctorId;
        PatientId = patientId;
    }

    public bool IsAuthenticated { get; }

    public UserId UserId { get; } = new(Guid.NewGuid());

    public DoctorId? DoctorId { get; }

    public PatientId? PatientId { get; }

    public static FakeCurrentUser Anonymous() => new(false, []);

    public static FakeCurrentUser Doctor(DoctorId id) => new(true, [Roles.Doctor], doctorId: id);

    public static FakeCurrentUser Patient(PatientId id) => new(true, [Roles.Patient], patientId: id);

    public bool IsInRole(string role) => roles.Contains(role);
}
