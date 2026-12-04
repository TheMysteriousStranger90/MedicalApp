using System.Security.Claims;

namespace Medical.Client.Authentication;

public static class CallerExtensions
{
    public static string? DoctorId(this ClaimsPrincipal user) => user?.FindFirstValue(ClientClaimTypes.DoctorId);

    public static string? PatientId(this ClaimsPrincipal user) => user?.FindFirstValue(ClientClaimTypes.PatientId);

    public static bool IsDoctor(this ClaimsPrincipal user) => user?.IsInRole(Roles.Doctor) == true;

    public static bool IsPatient(this ClaimsPrincipal user) => user?.IsInRole(Roles.Patient) == true;

    public static bool IsAdministrator(this ClaimsPrincipal user) => user?.IsInRole(Roles.Administrator) == true;

    /// <summary>Signed in with an address known to be unconfirmed (sessions without the claim are not asked).</summary>
    public static bool HasUnconfirmedEmail(this ClaimsPrincipal user) =>
        user?.Identity?.IsAuthenticated == true && user.FindFirstValue(ClientClaimTypes.EmailVerified) == "false";
}
