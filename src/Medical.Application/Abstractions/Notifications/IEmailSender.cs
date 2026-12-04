using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Notifications;

/// <summary>Delivers a rendered e-mail to the mail server.</summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends <paramref name="message"/>. Expected failures are returned: <see cref="NotificationErrors.SmtpUnavailable"/>
    /// when the server cannot be reached or fails (worth retrying), <see cref="NotificationErrors.RecipientRejected"/>
    /// when it refuses the sender or recipient permanently. Cancelling <paramref name="cancellationToken"/> throws
    /// <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
