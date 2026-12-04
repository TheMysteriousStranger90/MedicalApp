using Microsoft.Extensions.Options;

namespace Medical.Application.Common;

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

        if (options.Currency is not { Length: 3 } || !options.Currency.All(char.IsAsciiLetterUpper))
        {
            failures.Add("Clinic:Currency must be a three-letter ISO 4217 code.");
        }

        if (options.SlotHorizonDays is < 7 or > 366)
        {
            failures.Add("Clinic:SlotHorizonDays must be between 7 and 366.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
