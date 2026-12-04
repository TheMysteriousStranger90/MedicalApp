using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Common;

public sealed class NotificationOptionsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("localhost:7082")]
    [InlineData("/Account")]
    [InlineData("ftp://clinic.example")]
    [InlineData("https://clinic.example/?a=1")]
    public void Validate_AppBaseUrlNotAbsoluteHttp_Fails(string appBaseUrl)
    {
        var validator = new NotificationOptionsValidator();

        var result = validator.Validate(null, new NotificationOptions { AppBaseUrl = appBaseUrl });

        Assert.True(result.Failed);
        Assert.Contains("AppBaseUrl", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://localhost:7082")]
    [InlineData("http://clinic.example/portal/")]
    public void Validate_AbsoluteHttpUrl_Succeeds(string appBaseUrl)
    {
        var validator = new NotificationOptionsValidator();

        var result = validator.Validate(null, new NotificationOptions { AppBaseUrl = appBaseUrl });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ConfirmEmailUrl_BaseUrlWithTrailingSlash_JoinsWithOneSlash()
    {
        var options = new NotificationOptions { AppBaseUrl = "https://clinic.example/" };
        var userId = new UserId(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"));

        var url = options.ConfirmEmailUrl(userId, "abc-_123");

        Assert.Equal("https://clinic.example/Account/ConfirmEmail?userId=0f8fad5b-d9cb-469f-a165-70867728950e&token=abc-_123", url);
    }
}
