using Medical.Client.Authentication;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.MedicalRecords;

/// <summary>Patients see their own records; doctors those of their patients. The service enforces both.</summary>
public sealed class IndexModel(
    PatientService.PatientServiceClient patients,
    MedicalRecordService.MedicalRecordServiceClient records) : PageModel
{
    private const int PageSize = 10;

    [BindProperty(SupportsGet = true)]
    public string? PatientId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? PageToken { get; set; }

    public Patient Patient { get; private set; } = new();

    public IReadOnlyList<MedicalRecord> Records { get; private set; } = [];

    public string NextPageToken { get; private set; } = string.Empty;

    public IDictionary<string, string?> RouteValues => new Dictionary<string, string?>
    {
        ["patientId"] = PatientId,
        ["pageToken"] = PageToken
    }.Where(pair => !string.IsNullOrEmpty(pair.Value)).ToDictionary();

    public async Task<IActionResult> OnGetAsync()
    {
        PatientId ??= User.PatientId();
        if (string.IsNullOrEmpty(PatientId))
        {
            return NotFound();
        }

        Patient = (await patients.GetPatientAsync(new GetPatientRequest { PatientId = PatientId })).Patient;
        var response = await records.ListMedicalRecordsAsync(new ListMedicalRecordsRequest
        {
            PatientId = PatientId,
            PageSize = PageSize,
            PageToken = PageToken ?? string.Empty
        });
        Records = response.MedicalRecords;
        NextPageToken = response.NextPageToken;
        return Page();
    }
}
