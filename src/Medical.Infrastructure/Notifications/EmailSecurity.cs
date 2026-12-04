namespace Medical.Infrastructure.Notifications;

/// <summary>How the connection to the SMTP server is secured.</summary>
public enum EmailSecurity
{
    /// <summary>Plain text; only for a local development mail catcher.</summary>
    None,

    /// <summary>Connects in plain text and upgrades with STARTTLS (usually port 587); fails if the server does not offer it.</summary>
    StartTls,

    /// <summary>TLS from the first byte (implicit TLS, usually port 465).</summary>
    SslOnConnect
}
