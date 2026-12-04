namespace Medical.Application.Abstractions.Notifications;

/// <summary>A rendered e-mail ready to be sent.</summary>
/// <param name="To">The recipient address.</param>
/// <param name="Subject">The subject line.</param>
/// <param name="HtmlBody">The HTML alternative.</param>
/// <param name="TextBody">The plain-text alternative.</param>
/// <param name="Attachments">Files to attach; empty when there are none.</param>
/// <param name="MessageId">
/// The id of the outbox message. The sender derives the <c>Message-Id</c> header (<c>&lt;id@medicalapp&gt;</c>) from it,
/// so a retry of the same message carries the same header and mail systems can recognise a duplicate.
/// </param>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody,
    IReadOnlyList<EmailAttachment> Attachments,
    Guid MessageId);
