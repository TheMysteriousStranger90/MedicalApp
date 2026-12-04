namespace Medical.GrpcService.Security;

internal static class RateLimitPolicies
{
    /// <summary>Sign-in and registration: small fixed window per client IP against brute force and credential stuffing.</summary>
    public const string Auth = "auth";
}
