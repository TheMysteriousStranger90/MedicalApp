using System.Text;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Identity;

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public const int MinimumKeyBytes = 64;

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (Encoding.UTF8.GetByteCount(options.SigningKey) < MinimumKeyBytes)
        {
            failures.Add($"Jwt:SigningKey must be at least {MinimumKeyBytes} bytes; set it with user secrets or the Jwt__SigningKey environment variable.");
        }

        if (options.AccessTokenLifetime < TimeSpan.FromMinutes(5) || options.AccessTokenLifetime > TimeSpan.FromHours(24))
        {
            failures.Add("Jwt:AccessTokenLifetime must be between 5 minutes and 24 hours.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
