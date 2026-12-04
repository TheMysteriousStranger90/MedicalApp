using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Appointments;

/// <summary>Everyone sees the appointments the service lets them see: patients their own, doctors theirs, admins all.</summary>
public sealed class IndexModel(AppointmentService.AppointmentServiceClient appointments, TimeProvider timeProvider) : PageModel
{
    private const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public AppointmentStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool UpcomingOnly { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? PageToken { get; set; }

    public IReadOnlyList<Appointment> Appointments { get; private set; } = [];

    public string NextPageToken { get; private set; } = string.Empty;

    public IDictionary<string, string?> RouteValues => new Dictionary<string, string?>
    {
        ["status"] = Status?.ToString(),
        ["upcomingOnly"] = UpcomingOnly ? bool.TrueString.ToLower(CultureInfo.InvariantCulture) : null,
        ["pageToken"] = PageToken
    }.Where(pair => !string.IsNullOrEmpty(pair.Value)).ToDictionary();

    public async Task OnGetAsync()
    {
        var request = new ListAppointmentsRequest
        {
            Status = Status ?? AppointmentStatus.Unspecified,
            PageSize = PageSize,
            PageToken = PageToken ?? string.Empty
        };
        if (UpcomingOnly)
        {
            request.StartTimeFrom = Timestamp.FromDateTimeOffset(timeProvider.GetUtcNow());
        }

        var response = await appointments.ListAppointmentsAsync(request);
        Appointments = response.Appointments;
        NextPageToken = response.NextPageToken;
    }
}
