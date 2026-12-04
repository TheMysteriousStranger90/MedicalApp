using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Common;
using Medical.Domain.Common;
using Microsoft.Extensions.Options;

namespace Medical.Application.Features.Notifications.EmailConfirmation;

/// <summary>
/// Sends the confirmation e-mail. The token is generated here, at sending time, and exists only in the e-mail; an
/// account that is gone or already confirmed needs no e-mail and the message is skipped.
/// </summary>
internal sealed class SendEmailConfirmation(
    IIdentityService identityService,
    IEmailRenderer renderer,
    IEmailSender sender,
    OutboxContext outboxContext,
    IOptions<NotificationOptions> options) : IOutboxMessageHandler<EmailConfirmationRequested>
{
    public async Task<OutboxResult> HandleAsync(EmailConfirmationRequested message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var userId = new UserId(message.UserId);

        var email = await identityService.GetEmailAsync(userId, cancellationToken);
        if (email is null)
        {
            return OutboxResult.Skip(IdentityErrors.UserNotFound.Code);
        }

        if (email.IsConfirmed)
        {
            return OutboxResult.Skip(IdentityErrors.EmailAlreadyConfirmed.Code);
        }

        var token = await identityService.GenerateEmailConfirmationTokenAsync(userId, cancellationToken);
        if (token.IsFailure)
        {
            // The account was deleted between the two reads.
            return OutboxResult.Skip(token.Error.Code);
        }

        var model = new EmailConfirmationEmail(options.Value.ConfirmEmailUrl(userId, token.Value));
        var (html, text) = await renderer.RenderAsync(model, cancellationToken);
        var sent = await sender.SendAsync(
            new EmailMessage(email.Address, EmailConfirmationEmail.Subject, html, text, [], outboxContext.MessageId),
            cancellationToken);
        return sent.ToOutboxResult();
    }
}
