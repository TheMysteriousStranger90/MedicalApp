using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Features.Notifications.EmailConfirmation;

/// <summary>The confirmation e-mail: a link and nothing else (no names, no medical data).</summary>
public sealed record EmailConfirmationEmail(string ConfirmUrl) : IEmailTemplateModel
{
    public const string Subject = "Confirm your e-mail address";

    public string ToText() =>
        $"""
        Please confirm your e-mail address for MedicalApp by opening this link:

        {ConfirmUrl}

        The link is valid for 24 hours. If you did not create a MedicalApp account, you can ignore this e-mail.
        """;
}
