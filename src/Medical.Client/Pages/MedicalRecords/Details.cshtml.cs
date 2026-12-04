using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Client.Formatting;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.MedicalRecords;

public sealed class DetailsModel(MedicalRecordService.MedicalRecordServiceClient records, ClinicClock clock) : PageModel
{
    public MedicalRecord Record { get; private set; } = new();

    [BindProperty]
    public NewLabResult LabResult { get; set; } = new();

    /// <summary>Only the author adds lab results; the service enforces it as well.</summary>
    public bool CanAddLabResult => User.IsDoctor() && User.DoctorId() == Record.DoctorId;

    public async Task OnGetAsync(string id)
    {
        await LoadAsync(id);
        LabResult.TestDate = clock.Today;
    }

    public async Task<IActionResult> OnPostAddLabResultAsync(string id)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(id);
            return Page();
        }

        try
        {
            await records.AddLabResultAsync(new AddLabResultRequest
            {
                MedicalRecordId = id,
                LabResult = new Medical.Contracts.V1.LabResultInput
                {
                    TestName = LabResult.TestName,
                    Result = LabResult.Result,
                    ReferenceRange = LabResult.ReferenceRange ?? string.Empty,
                    TestDate = LabResult.TestDate!.Value.ToProto(),
                    LabName = LabResult.LabName ?? string.Empty,
                    IsAbnormal = LabResult.IsAbnormal,
                    Comments = LabResult.Comments ?? string.Empty
                }
            });
            TempData["StatusMessage"] = "The lab result is added.";
            return RedirectToPage(new { id });
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception, prefix: nameof(LabResult));
            await LoadAsync(id);
            return Page();
        }
    }

    private async Task LoadAsync(string id) =>
        Record = (await records.GetMedicalRecordAsync(new GetMedicalRecordRequest { MedicalRecordId = id })).MedicalRecord;

    public sealed class NewLabResult
    {
        [Required]
        [StringLength(500)]
        [Display(Name = "Test")]
        public string TestName { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Result { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Reference range")]
        public string? ReferenceRange { get; set; }

        [Required]
        [Display(Name = "Test date")]
        public DateOnly? TestDate { get; set; }

        [StringLength(500)]
        [Display(Name = "Laboratory")]
        public string? LabName { get; set; }

        [Display(Name = "Abnormal")]
        public bool IsAbnormal { get; set; }

        [StringLength(500)]
        public string? Comments { get; set; }
    }
}
