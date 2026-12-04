using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Notifications;

public static class NotificationResultExtensions
{
    /// <summary>
    /// Maps the outcome of sending an e-mail to the outbox outcome: sent is processed, an unavailable server is
    /// retried later, anything else (for example a rejected recipient) fails for good.
    /// </summary>
    public static OutboxResult ToOutboxResult(this Result sent)
    {
        ArgumentNullException.ThrowIfNull(sent);
        if (sent.IsSuccess)
        {
            return OutboxResult.Processed;
        }

        return sent.Error.Code == NotificationErrors.SmtpUnavailable.Code
            ? OutboxResult.Retry(sent.Error.Code)
            : OutboxResult.Fail(sent.Error.Code);
    }
}
