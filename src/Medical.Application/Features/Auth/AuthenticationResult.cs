namespace Medical.Application.Features.Auth;

public sealed record AuthenticationResult(
    string Token,
    DateTimeOffset ExpiresAt,
    Guid UserId,
    IReadOnlyList<string> Roles,
    Guid? DoctorId,
    Guid? PatientId,
    bool EmailVerified);
