using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Patients;

public sealed class IndexModel(PatientService.PatientServiceClient patients) : PageModel
{
    private const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public string? PageToken { get; set; }

    public IReadOnlyList<Patient> Patients { get; private set; } = [];

    public string NextPageToken { get; private set; } = string.Empty;

    public IDictionary<string, string?> RouteValues =>
        string.IsNullOrEmpty(PageToken) ? new Dictionary<string, string?>() : new Dictionary<string, string?> { ["pageToken"] = PageToken };

    public async Task OnGetAsync()
    {
        var response = await patients.ListPatientsAsync(new ListPatientsRequest { PageSize = PageSize, PageToken = PageToken ?? string.Empty });
        Patients = response.Patients;
        NextPageToken = response.NextPageToken;
    }
}
