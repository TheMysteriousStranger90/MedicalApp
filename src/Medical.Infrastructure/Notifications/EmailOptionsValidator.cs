using Medical.Infrastructure.Outbox;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Medical.Infrastructure.Notifications;

/// <summary>
/// Checks <see cref="EmailOptions"/> only when the outbox processor runs in this instance: without it nothing is sent,
/// so a host that only serves gRPC does not need a mail server configured.
/// </summary>
internal sealed class EmailOptionsValidator(IOptions<OutboxOptions> outbox) : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!outbox.Value.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            failures.Add("Email:Host is required.");
        }

        if (options.Port is < 1 or > 65535)
        {
            failures.Add("Email:Port must be between 1 and 65535.");
        }

        if (!Enum.IsDefined(options.Security))
        {
            failures.Add("Email:Security must be None, StartTls or SslOnConnect.");
        }

        if (!MailboxAddress.TryParse(options.FromAddress, out var from) || from is null || !from.Address.Contains('@', StringComparison.Ordinal))
        {
            failures.Add("Email:FromAddress must be a valid e-mail address.");
        }

        if (!string.IsNullOrEmpty(options.UserName) && string.IsNullOrEmpty(options.Password))
        {
            failures.Add("Email:Password is required when Email:UserName is set; use user secrets or the Email__Password environment variable.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
