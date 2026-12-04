namespace Medical.Infrastructure.Identity;

/// <summary>Bound from the "Jwt" section. The signing key comes from user secrets or the environment, never from appsettings.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    /// <summary>HMAC-SHA512 key, at least 64 bytes.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromHours(8);
}
