using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Notifications.EmailConfirmation;

/// <summary>
/// Asks for a confirmation e-mail to the account's current address. Carries the account id only: the address is read
/// and the token generated when the e-mail is sent, so the outbox never holds either.
/// </summary>
[OutboxMessageType("identity.email-confirmation-requested")]
public sealed record EmailConfirmationRequested(Guid UserId) : IOutboxMessage;
