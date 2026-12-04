namespace Medical.Client.Authentication;

/// <summary>Claims of the cookie principal. The access token itself is stored in the authentication ticket.</summary>
public static class ClientClaimTypes
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Role = "role";
    public const string DoctorId = "doctor_id";
    public const string PatientId = "patient_id";

    /// <summary>"true" or "false": whether the e-mail address was confirmed at sign-in (or on the confirmation page since).</summary>
    public const string EmailVerified = "email_verified";
    public const string AccessTokenName = "access_token";
}
