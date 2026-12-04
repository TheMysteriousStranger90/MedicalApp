using Grpc.Core;
using Medical.Client.Errors;
using Medical.Client.Formatting;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Doctors;

public sealed class DetailsModel(
    DoctorService.DoctorServiceClient doctors,
    ScheduleService.ScheduleServiceClient schedules,
    AppointmentService.AppointmentServiceClient appointments,
    ClinicClock clock) : PageModel
{
    public const int DaysAhead = 14;

    public Doctor Doctor { get; private set; } = new();

    public IReadOnlyList<IGrouping<DateOnly, TimeSlot>> SlotsByDay { get; private set; } = [];

    public async Task OnGetAsync(string id)
    {
        Doctor = (await doctors.GetDoctorAsync(new GetDoctorRequest { DoctorId = id })).Doctor;

        var today = clock.Today;
        var slots = await schedules.ListAvailableTimeSlotsAsync(new ListAvailableTimeSlotsRequest
        {
            DoctorId = id,
            FromDate = today.ToProto(),
            ToDate = today.AddDays(DaysAhead - 1).ToProto()
        });
        SlotsByDay = [.. slots.TimeSlots.GroupBy(slot => DateOnly.FromDateTime(clock.ToClinicTime(slot.StartTime).DateTime))];
    }

    public async Task<IActionResult> OnPostBookAsync(string id, string slotId)
    {
        try
        {
            var booked = await appointments.BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slotId });
            TempData["StatusMessage"] = $"Your appointment on {clock.FormatDateTime(booked.Appointment.StartTime)} is booked.";
            return RedirectToPage("/Appointments/Details", new { id = booked.Appointment.AppointmentId });
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            TempData["StatusMessage"] = "Error: " + exception.UserMessage();
            return RedirectToPage(new { id });
        }
    }
}
