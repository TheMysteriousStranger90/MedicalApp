using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Appointments;

/// <summary>Shows one appointment and the actions the caller may take; the service re-checks every one of them.</summary>
public sealed class DetailsModel(AppointmentService.AppointmentServiceClient appointments, TimeProvider timeProvider) : PageModel
{
    public Appointment Appointment { get; private set; } = new();

    [BindProperty]
    public CompletionInput Completion { get; set; } = new();

    public bool HasStarted => Appointment.StartTime is { } start && start.ToDateTimeOffset() <= timeProvider.GetUtcNow();

    public bool CanMarkPaid =>
        !Appointment.IsPaid && Appointment.Status != AppointmentStatus.Cancelled && (User.IsDoctor() || User.IsAdministrator());

    public async Task OnGetAsync(string id) => await LoadAsync(id);

    public Task<IActionResult> OnPostSymptomsAsync(string id, string? symptoms) =>
        RunAsync(id, "Your symptoms are saved.", () => appointments.UpdateAppointmentAsync(
            new UpdateAppointmentRequest { AppointmentId = id, Symptoms = symptoms ?? string.Empty }).ResponseAsync);

    public Task<IActionResult> OnPostNotesAsync(string id, string? notes) =>
        RunAsync(id, "The notes are saved.", () => appointments.UpdateAppointmentAsync(
            new UpdateAppointmentRequest { AppointmentId = id, Notes = notes ?? string.Empty }).ResponseAsync);

    public Task<IActionResult> OnPostCancelAsync(string id, string? reason) =>
        RunAsync(id, "The appointment is cancelled and its time slot is free again.", () => appointments.CancelAppointmentAsync(
            new CancelAppointmentRequest { AppointmentId = id, Reason = reason ?? string.Empty }).ResponseAsync);

    public Task<IActionResult> OnPostMarkPaidAsync(string id) =>
        RunAsync(id, "The payment is recorded.", () => appointments.MarkAppointmentPaidAsync(
            new MarkAppointmentPaidRequest { AppointmentId = id }).ResponseAsync);

    public async Task<IActionResult> OnPostCompleteAsync(string id)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(id);
            return Page();
        }

        try
        {
            await appointments.CompleteAppointmentAsync(new CompleteAppointmentRequest
            {
                AppointmentId = id,
                Diagnosis = Completion.Diagnosis,
                Treatment = Completion.Treatment,
                Prescriptions = Completion.Prescriptions ?? string.Empty,
                Notes = Completion.Notes ?? string.Empty
            });
            TempData["StatusMessage"] = "The appointment is completed and its medical record is created.";
            return RedirectToPage(new { id });
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception, prefix: nameof(Completion));
            await LoadAsync(id);
            return Page();
        }
    }

    private async Task LoadAsync(string id) =>
        Appointment = (await appointments.GetAppointmentAsync(new GetAppointmentRequest { AppointmentId = id })).Appointment;

    /// <summary>Post-redirect-get: the outcome goes into the status message, the page is reloaded with fresh data.</summary>
    private async Task<IActionResult> RunAsync(string id, string successMessage, Func<Task> call)
    {
        try
        {
            await call();
            TempData["StatusMessage"] = successMessage;
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            TempData["StatusMessage"] = "Error: " + exception.UserMessage();
        }

        return RedirectToPage(new { id });
    }

    public sealed class CompletionInput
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
