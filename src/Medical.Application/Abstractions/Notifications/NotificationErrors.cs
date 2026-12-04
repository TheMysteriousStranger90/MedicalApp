using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Notifications;

/// <summary>Failures of e-mail notifications.</summary>
public static class NotificationErrors
{
    public static readonly Error SmtpUnavailable =
        Error.RuleViolation("notifications.smtp-unavailable", "The mail server is unreachable or failed to accept the message.");

    public static readonly Error RecipientRejected =
        Error.RuleViolation("notifications.recipient-rejected", "The mail server permanently rejected the sender or the recipient.");

    public static readonly Error EmailNotConfirmed =
        Error.RuleViolation("notifications.email-not-confirmed", "The recipient's e-mail address is not confirmed.");

    public static readonly Error RecipientNotFound =
        Error.NotFound("notifications.recipient-not-found", "The recipient's account no longer exists.");

    public static readonly Error Outdated =
        Error.RuleViolation("notifications.outdated", "The notification no longer applies to the current state of the appointment.");
}
