namespace Medical.Infrastructure.Identity;

/// <summary>Claim names in MedicalApp access tokens (short JWT names, no inbound claim mapping).</summary>
public static class MedicalClaimTypes
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string Email = "email";
    public const string DoctorId = "doctor_id";
    public const string PatientId = "patient_id";

    /// <summary>Whether the e-mail address was confirmed when the token was issued (JSON boolean).</summary>
    public const string EmailVerified = "email_verified";
}
