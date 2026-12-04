using Medical.Application.Common;

namespace Medical.Application.Tests.Common;

public sealed class ClinicOptionsValidatorTests
{
    [Fact]
    public void Validate_UnknownTimeZone_Fails()
    {
        var validator = new ClinicOptionsValidator();

        var result = validator.Validate(null, new ClinicOptions { TimeZoneId = "Mars/Olympus_Mons" });

        Assert.True(result.Failed);
        Assert.Contains("TimeZoneId", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Defaults_Succeed()
    {
        var validator = new ClinicOptionsValidator();

        var result = validator.Validate(null, new ClinicOptions());

        Assert.True(result.Succeeded);
    }
}
