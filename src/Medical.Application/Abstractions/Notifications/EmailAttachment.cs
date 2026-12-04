namespace Medical.Application.Abstractions.Notifications;

/// <summary>A file sent along with an e-mail.</summary>
/// <param name="FileName">The name the recipient sees, for example <c>invite.ics</c>.</param>
/// <param name="ContentType">The full MIME type, parameters included, for example <c>text/calendar; method=REQUEST</c>.</param>
/// <param name="Content">The raw bytes.</param>
public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);
