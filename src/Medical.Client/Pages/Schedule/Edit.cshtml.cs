using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Errors;
using Medical.Client.Formatting;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Schedule;

public sealed class EditModel(ScheduleService.ScheduleServiceClient schedules) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task OnGetAsync(string id)
    {
        var schedule = (await schedules.GetScheduleAsync(new GetScheduleRequest { ScheduleId = id })).Schedule;
        Input = new InputModel
        {
            DayOfWeek = schedule.DayOfWeek.ToDayOfWeek(),
            StartTime = schedule.StartTime.ToTimeOnly(),
            EndTime = schedule.EndTime.ToTimeOnly(),
            SlotDurationMinutes = schedule.SlotDurationMinutes,
            IsAvailable = schedule.IsAvailable,
            Notes = schedule.Notes
        };
    }

    public async Task<IActionResult> OnPostAsync(string id)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await schedules.UpdateScheduleAsync(new UpdateScheduleRequest
            {
                ScheduleId = id,
                DayOfWeek = Input.DayOfWeek.ToProto(),
                StartTime = Input.StartTime!.Value.ToProto(),
                EndTime = Input.EndTime!.Value.ToProto(),
                SlotDurationMinutes = Input.SlotDurationMinutes,
                IsAvailable = Input.IsAvailable,
                Notes = Input.Notes ?? string.Empty
            });
            TempData["StatusMessage"] = "The schedule is updated.";
            return RedirectToPage("./Index");
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception);
            return Page();
        }
    }

    public sealed class InputModel : IValidatableObject
    {
        [Display(Name = "Day of the week")]
        public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

        [Required]
        [Display(Name = "Start time")]
        public TimeOnly? StartTime { get; set; } = new TimeOnly(9, 0);

        [Required]
        [Display(Name = "End time")]
        public TimeOnly? EndTime { get; set; } = new TimeOnly(13, 0);

        [Range(5, 120)]
        [Display(Name = "Slot length (minutes)")]
        public int SlotDurationMinutes { get; set; } = 30;

        [Display(Name = "Open for booking")]
        public bool IsAvailable { get; set; } = true;

        [StringLength(500)]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartTime >= EndTime)
            {
                yield return new ValidationResult("The end time must be after the start time.", [nameof(EndTime)]);
            }
        }
    }
}
