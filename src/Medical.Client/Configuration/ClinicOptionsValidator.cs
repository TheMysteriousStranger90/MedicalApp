using System.Globalization;
using Microsoft.Extensions.Options;

namespace Medical.Client.Configuration;

internal sealed class ClinicOptionsValidator : IValidateOptions<ClinicOptions>
{
    public ValidateOptionsResult Validate(string? name, ClinicOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> failures = [];

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZoneId, out _))
        {
            failures.Add($"Clinic:TimeZoneId '{options.TimeZoneId}' is not a known time zone.");
        }

        try
        {
            _ = CultureInfo.GetCultureInfo(options.Culture, predefinedOnly: true);
        }
        catch (CultureNotFoundException)
        {
            failures.Add($"Clinic:Culture '{options.Culture}' is not a known culture.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
