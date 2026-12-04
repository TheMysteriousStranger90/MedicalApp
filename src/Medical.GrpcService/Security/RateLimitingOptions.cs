namespace Medical.GrpcService.Security;

/// <summary>Bound from the "RateLimiting" section. Limits are per instance: with N instances a caller gets about N times as much.</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Sign-in and registration attempts per client IP per window.</summary>
    public int AuthPermitLimit { get; set; } = 10;

    public TimeSpan AuthWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Burst size of the general per-caller limit (user when signed in, IP otherwise).</summary>
    public int GeneralTokenLimit { get; set; } = 100;

    public int GeneralTokensPerPeriod { get; set; } = 50;

    public TimeSpan GeneralReplenishmentPeriod { get; set; } = TimeSpan.FromSeconds(10);
}
