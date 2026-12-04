using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Patients;

public sealed class DetailsModel(PatientService.PatientServiceClient patients) : PageModel
{
    public Patient Patient { get; private set; } = new();

    public async Task OnGetAsync(string id) =>
        Patient = (await patients.GetPatientAsync(new GetPatientRequest { PatientId = id })).Patient;
}
