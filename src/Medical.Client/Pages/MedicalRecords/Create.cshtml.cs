using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.MedicalRecords;

/// <summary>A doctor writes a record for one of their patients outside an appointment.</summary>
public sealed class CreateModel(
    PatientService.PatientServiceClient patients,
    MedicalRecordService.MedicalRecordServiceClient records) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string PatientId { get; set; } = string.Empty;

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public Patient Patient { get; private set; } = new();

    public async Task OnGetAsync() => await LoadPatientAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadPatientAsync();
            return Page();
        }

        try
        {
            var created = await records.CreateMedicalRecordAsync(new CreateMedicalRecordRequest
            {
                PatientId = PatientId,
                Diagnosis = Input.Diagnosis,
                Treatment = Input.Treatment,
                Prescriptions = Input.Prescriptions ?? string.Empty,
                Notes = Input.Notes ?? string.Empty
            });
            TempData["StatusMessage"] = "The medical record is saved.";
            return RedirectToPage("./Details", new { id = created.MedicalRecord.MedicalRecordId });
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception);
            await LoadPatientAsync();
            return Page();
        }
    }

    private async Task LoadPatientAsync() =>
        Patient = (await patients.GetPatientAsync(new GetPatientRequest { PatientId = PatientId })).Patient;

    public sealed class InputModel
    {
        [Required]
        [StringLength(4000)]
        public string Diagnosis { get; set; } = string.Empty;

        [Required]
        [StringLength(4000)]
        public string Treatment { get; set; } = string.Empty;

        [StringLength(4000)]
        public string? Prescriptions { get; set; }

        [StringLength(4000)]
        public string? Notes { get; set; }
    }
}
