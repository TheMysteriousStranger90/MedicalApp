using Medical.Infrastructure.Notifications;
using Medical.Infrastructure.Outbox;
using Microsoft.Extensions.Options;

namespace Medical.GrpcService.IntegrationTests.Notifications;

public sealed class EmailOptionsValidatorTests
{
    [Fact]
    public void Validate_OutboxDisabledAndNothingConfigured_Succeeds()
    {
        var validator = CreateValidator(outboxEnabled: false);

        var result = validator.Validate(null, new EmailOptions { Host = string.Empty, FromAddress = string.Empty });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_OutboxEnabledAndHostMissing_Fails()
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid(options => options.Host = string.Empty));

        Assert.True(result.Failed);
        Assert.Contains("Email:Host", string.Join(' ', result.Failures!), StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_OutboxEnabledAndFromAddressInvalid_Fails()
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid(options => options.FromAddress = "nobody"));

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData("MedicalApp <no-reply@medicalapp.local>")]
    [InlineData("<no-reply@medicalapp.local>")]
    [InlineData("\"MedicalApp\" no-reply@medicalapp.local")]
    public void Validate_FromAddressWithDisplayNameOrBrackets_Fails(string fromAddress)
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid(options => options.FromAddress = fromAddress));

        Assert.True(result.Failed);
        Assert.Contains("Email:FromAddress", string.Join(' ', result.Failures!), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("no-reply@medicalapp.local")]
    [InlineData(" no-reply@clinic.example ")]
    public void Validate_BareFromAddress_Succeeds(string fromAddress)
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid(options => options.FromAddress = fromAddress));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_OutboxEnabledAndUserNameWithoutPassword_Fails()
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid(options => options.UserName = "smtp-user"));

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_OutboxEnabledAndComplete_Succeeds()
    {
        var validator = CreateValidator(outboxEnabled: true);

        var result = validator.Validate(null, Valid());

        Assert.True(result.Succeeded);
    }

    private static EmailOptionsValidator CreateValidator(bool outboxEnabled) =>
        new(Options.Create(new OutboxOptions { Enabled = outboxEnabled }));

    private static EmailOptions Valid(Action<EmailOptions>? change = null)
    {
        var options = new EmailOptions { Host = "smtp.example.test", Port = 587, FromAddress = "no-reply@medicalapp.local" };
        change?.Invoke(options);
        return options;
    }
}
