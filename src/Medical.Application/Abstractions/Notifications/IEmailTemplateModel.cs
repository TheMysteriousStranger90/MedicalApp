namespace Medical.Application.Abstractions.Notifications;

/// <summary>
/// The data of one e-mail template. The plain-text alternative is written by hand next to the model instead of being
/// parsed out of the HTML, so it reads as a text message and never contains markup.
/// </summary>
public interface IEmailTemplateModel
{
    string ToText();
}
