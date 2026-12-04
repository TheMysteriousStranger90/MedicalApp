using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Medical.Application.Abstractions.Notifications;
using Medical.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Medical.Infrastructure.Notifications;

/// <summary>
/// Sends one e-mail per call over a fresh SMTP connection (the volume is low and a long-lived connection would have to
/// survive idle timeouts). Never logs addresses, names or the password: only the outbox message id and error codes.
/// Once the server has accepted the message the result is success, whatever happens on QUIT: a retry would send a
/// second e-mail (and a second invite).
/// </summary>
internal sealed partial class SmtpEmailSender(IOptions<EmailOptions> options, TimeProvider clock, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan NetworkTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan QuitTimeout = TimeSpan.FromSeconds(5);

    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var settings = options.Value;

        if (!MailboxAddress.TryParse(message.To, out var recipient) || recipient is null || !recipient.Address.Contains('@', StringComparison.Ordinal))
        {
            return Failed(message, NotificationErrors.RecipientRejected, "InvalidRecipient");
        }

        using var mime = Build(message, recipient, settings);
        using var client = new SmtpClient { Timeout = (int)NetworkTimeout.TotalMilliseconds };

        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, ToSocketOptions(settings.Security), cancellationToken);
            if (!string.IsNullOrEmpty(settings.UserName))
            {
                await client.AuthenticateAsync(settings.UserName, settings.Password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(mime, cancellationToken);
        }
        catch (SmtpCommandException exception) when (
            exception.ErrorCode is SmtpErrorCode.SenderNotAccepted or SmtpErrorCode.RecipientNotAccepted
            && (int)exception.StatusCode >= 500)
        {
            return Failed(message, NotificationErrors.RecipientRejected, exception.GetType().Name);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Not our token: an internal timeout.
            return Failed(message, NotificationErrors.SmtpUnavailable, nameof(OperationCanceledException));
        }
        catch (Exception exception) when (exception is SmtpCommandException or SmtpProtocolException or ProtocolException
            or IOException or SocketException or TimeoutException or System.Security.Authentication.AuthenticationException
            or MailKit.Security.AuthenticationException or ServiceNotConnectedException or ServiceNotAuthenticatedException)
        {
            return Failed(message, NotificationErrors.SmtpUnavailable, exception.GetType().Name);
        }

        await DisconnectQuietlyAsync(client, message.MessageId);
        return Result.Success();
    }

    /// <summary>
    /// Says goodbye after the message was accepted. Best effort and deliberately not tied to the caller's token: the
    /// outbox lease firing now must not turn a delivered e-mail into a retry. A short timeout of its own bounds it.
    /// </summary>
    private async Task DisconnectQuietlyAsync(SmtpClient client, Guid messageId)
    {
        using var timeout = new CancellationTokenSource(QuitTimeout, clock);
        try
        {
            await client.DisconnectAsync(quit: true, timeout.Token);
        }
        catch (Exception exception) when (exception is IOException or SocketException or SmtpCommandException
            or SmtpProtocolException or OperationCanceledException)
        {
            var exceptionType = exception.GetType().Name;
            LogQuitFailed(logger, messageId, exceptionType);
        }
    }

    private MimeMessage Build(EmailMessage message, MailboxAddress recipient, EmailOptions settings)
    {
        var mime = new MimeMessage
        {
            Subject = message.Subject,
            Date = clock.GetUtcNow(),
            MessageId = $"{message.MessageId:D}@medicalapp"
        };
        mime.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress.Trim()));
        mime.To.Add(recipient);

        // multipart/alternative (text, then html) plus attachments; BodyBuilder picks multipart/mixed when there are any.
        var body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody };
        foreach (var attachment in message.Attachments)
        {
            body.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
        }

        mime.Body = body.ToMessageBody();
        return mime;
    }

    private static SecureSocketOptions ToSocketOptions(EmailSecurity security) => security switch
    {
        EmailSecurity.None => SecureSocketOptions.None,
        EmailSecurity.StartTls => SecureSocketOptions.StartTls,
        EmailSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => throw new ArgumentOutOfRangeException(nameof(security), security, "Unknown e-mail security mode.")
    };

    private Result Failed(EmailMessage message, Error error, string exceptionType)
    {
        LogFailed(logger, message.MessageId, error.Code, exceptionType);
        return error;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending e-mail of outbox message {MessageId} failed: {ErrorCode} ({ExceptionType})")]
    private static partial void LogFailed(ILogger logger, Guid messageId, string errorCode, string exceptionType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "E-mail of outbox message {MessageId} was accepted; closing the SMTP session failed ({ExceptionType})")]
    private static partial void LogQuitFailed(ILogger logger, Guid messageId, string exceptionType);
}
