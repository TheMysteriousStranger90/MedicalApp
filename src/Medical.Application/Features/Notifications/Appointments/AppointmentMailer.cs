using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Domain.Common;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// The common last step of every appointment e-mail: look up the recipient's address (skip when the account is gone or
/// the address is not confirmed), render the template and send exactly one e-mail for the current outbox message.
/// </summary>
internal sealed class AppointmentMailer(
    IIdentityService identityService,
    IEmailRenderer renderer,
    IEmailSender sender,
    ICalendarInviteWriter inviteWriter,
    OutboxContext outboxContext)
{
    /// <summary>The organizer shown by calendar applications.</summary>
    public const string Organizer = "MedicalApp";

    /// <param name="calendarInvite">
    /// Builds the <c>.ics</c> attachment for the recipient's address (its attendee), or <see langword="null"/> for none.
    /// </param>
    public async Task<OutboxResult> SendAsync<TModel>(
        UserId recipient,
        string subject,
        TModel model,
        Func<string, EmailAttachment>? calendarInvite,
        CancellationToken cancellationToken)
        where TModel : class, IEmailTemplateModel
    {
        var email = await identityService.GetEmailAsync(recipient, cancellationToken);
        if (email is null)
        {
            return OutboxResult.Skip(NotificationErrors.RecipientNotFound.Code);
        }

        if (!email.IsConfirmed)
        {
            return OutboxResult.Skip(NotificationErrors.EmailNotConfirmed.Code);
        }

        var (html, text) = await renderer.RenderAsync(model, cancellationToken);
        IReadOnlyList<EmailAttachment> attachments = calendarInvite is null ? [] : [calendarInvite(email.Address)];
        var sent = await sender.SendAsync(
            new EmailMessage(email.Address, subject, html, text, attachments, outboxContext.MessageId),
            cancellationToken);
        return sent.ToOutboxResult();
    }

    /// <summary>
    /// The appointment as an <c>invite.ics</c> attachment that adds it to (or removes it from) the calendar of the
    /// attendee address it is given (the recipient's, known only once <see cref="SendAsync"/> has looked it up).
    /// </summary>
    public Func<string, EmailAttachment> CalendarInvite(AppointmentNotificationData appointment, string summary, bool isCancellation)
    {
        ArgumentNullException.ThrowIfNull(appointment);

        var method = isCancellation ? "CANCEL" : "REQUEST";
        return attendee =>
        {
            var invite = new CalendarInvite(
                appointment.AppointmentId, appointment.StartsAt, appointment.EndsAt, summary, Organizer, attendee, isCancellation);
            return new EmailAttachment("invite.ics", $"text/calendar; method={method}; charset=utf-8", inviteWriter.Write(invite));
        };
    }
}
