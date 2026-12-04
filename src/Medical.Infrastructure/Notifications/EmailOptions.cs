namespace Medical.Infrastructure.Notifications;

/// <summary>Bound from the "Email" section. Validated on start when the outbox processor is enabled.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public EmailSecurity Security { get; set; } = EmailSecurity.StartTls;

    /// <summary>Authenticate only when set; keep the secret in user secrets or <c>Email__Password</c>.</summary>
    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string FromAddress { get; set; } = string.Empty;

    public string? FromName { get; set; }
}
