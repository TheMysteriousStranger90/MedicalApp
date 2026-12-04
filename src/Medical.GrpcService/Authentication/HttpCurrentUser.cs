using System.Security.Claims;
using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Medical.Infrastructure.Identity;

namespace Medical.GrpcService.Authentication;

/// <summary>Reads the caller from the validated access token of the current call.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public UserId UserId => ReadGuid(MedicalClaimTypes.Subject) is { } id
        ? new UserId(id)
        : throw new InvalidOperationException("The caller is not authenticated.");

    public DoctorId? DoctorId => ReadGuid(MedicalClaimTypes.DoctorId) is { } id ? new DoctorId(id) : null;

    public PatientId? PatientId => ReadGuid(MedicalClaimTypes.PatientId) is { } id ? new PatientId(id) : null;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    private Guid? ReadGuid(string claimType) =>
        IsAuthenticated && Guid.TryParse(Principal?.FindFirstValue(claimType), out var value) ? value : null;
}
