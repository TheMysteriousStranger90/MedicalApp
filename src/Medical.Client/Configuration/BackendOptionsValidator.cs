using Microsoft.Extensions.Options;

namespace Medical.Client.Configuration;

/// <summary>Access tokens travel as call credentials, so the backend must be reached over TLS.</summary>
internal sealed class BackendOptionsValidator : IValidateOptions<BackendOptions>
{
    public ValidateOptionsResult Validate(string? name, BackendOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Address is not { IsAbsoluteUri: true, Scheme: "https" })
        {
            return ValidateOptionsResult.Fail("Backend:Address must be an absolute https:// address.");
        }

        if (options.CaCertificatePath is { Length: > 0 } path && !File.Exists(path))
        {
            return ValidateOptionsResult.Fail($"Backend:CaCertificatePath '{path}' does not exist.");
        }

        return ValidateOptionsResult.Success;
    }
}
