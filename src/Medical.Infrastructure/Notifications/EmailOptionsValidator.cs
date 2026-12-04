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

        if (!IsBareAddress(options.FromAddress))
        {
            failures.Add("Email:FromAddress must be a bare e-mail address such as no-reply@clinic.example (no display name or brackets; set Email:FromName for the name).");
        }

        if (!string.IsNullOrEmpty(options.UserName) && string.IsNullOrEmpty(options.Password))
        {
            failures.Add("Email:Password is required when Email:UserName is set; use user secrets or the Email__Password environment variable.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    /// <summary>
    /// An addr-spec only: the sender builds the From mailbox from it and the calendar invite puts it after
    /// <c>mailto:</c>, so a display-name form such as <c>MedicalApp &lt;no-reply@clinic&gt;</c> would break both.
    /// </summary>
    private static bool IsBareAddress(string? value) =>
        MailboxAddress.TryParse(value, out var mailbox)
        && mailbox is not null
        && string.IsNullOrEmpty(mailbox.Name)
        && mailbox.Address.Contains('@', StringComparison.Ordinal)
        && string.Equals(mailbox.Address, value?.Trim(), StringComparison.Ordinal);
}
