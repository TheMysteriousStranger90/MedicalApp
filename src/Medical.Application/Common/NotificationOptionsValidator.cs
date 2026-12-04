using Microsoft.Extensions.Options;

namespace Medical.Application.Common;

internal sealed class NotificationOptionsValidator : IValidateOptions<NotificationOptions>
{
    public ValidateOptionsResult Validate(string? name, NotificationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return Uri.TryCreate(options.AppBaseUrl, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
            && string.IsNullOrEmpty(url.Query) && string.IsNullOrEmpty(url.Fragment)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail("Notifications:AppBaseUrl must be an absolute http or https URL without query or fragment.");
    }
}
