using Medical.Domain.Common;

namespace Medical.Application.Common;

/// <summary>Settings of e-mail notifications, bound from the "Notifications" configuration section.</summary>
public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    /// <summary>The absolute http(s) address of the web client that links in e-mails point to, for example "https://localhost:7082".</summary>
    public string AppBaseUrl { get; set; } = string.Empty;

    /// <summary>The client's confirmation page with the account id and the (already URL-safe) token in the query.</summary>
    public string ConfirmEmailUrl(UserId userId, string token) =>
        $"{AppBaseUrl.TrimEnd('/')}/Account/ConfirmEmail?userId={userId.Value}&token={Uri.EscapeDataString(token)}";

    /// <summary>The client's page of one appointment.</summary>
    public string AppointmentUrl(Guid appointmentId) => $"{AppBaseUrl.TrimEnd('/')}/Appointments/Details/{appointmentId}";

    /// <summary>The client's page of one medical record (the visit summary).</summary>
    public string MedicalRecordUrl(Guid medicalRecordId) => $"{AppBaseUrl.TrimEnd('/')}/MedicalRecords/Details/{medicalRecordId}";
}
