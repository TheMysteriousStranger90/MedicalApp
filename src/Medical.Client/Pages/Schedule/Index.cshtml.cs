using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ScheduleMessage = Medical.Contracts.V1.Schedule;

namespace Medical.Client.Pages.Schedule;

public sealed class IndexModel(ScheduleService.ScheduleServiceClient schedules) : PageModel
{
    public IReadOnlyList<ScheduleMessage> Schedules { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var response = await schedules.ListSchedulesAsync(new ListSchedulesRequest { DoctorId = User.DoctorId() ?? string.Empty });
        Schedules = response.Schedules;
    }

    public Task<IActionResult> OnPostAvailabilityAsync(string id, bool isAvailable) =>
        RunAsync(isAvailable ? "The schedule is open for booking." : "The schedule is closed for new bookings.", () =>
            schedules.UpdateScheduleAsync(new UpdateScheduleRequest { ScheduleId = id, IsAvailable = isAvailable }).ResponseAsync);

    public Task<IActionResult> OnPostDeleteAsync(string id) =>
        RunAsync("The schedule is deleted.", () => schedules.DeleteScheduleAsync(new DeleteScheduleRequest { ScheduleId = id }).ResponseAsync);

    private async Task<IActionResult> RunAsync(string successMessage, Func<Task> call)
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

        return RedirectToPage();
    }
}
