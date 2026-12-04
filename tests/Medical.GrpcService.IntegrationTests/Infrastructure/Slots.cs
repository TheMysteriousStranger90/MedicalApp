using Medical.Contracts.V1;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

internal static class Slots
{
    /// <summary>Free slots of the doctor in the next three weeks, earliest first.</summary>
    public static async Task<IReadOnlyList<TimeSlot>> FreeSlotsAsync(this MedicalApiFactory factory, AccessToken caller, string doctorId)
    {
        var client = new ScheduleService.ScheduleServiceClient(factory.CreateInvoker(caller.Token));
        var today = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);
        var response = await client.ListAvailableTimeSlotsAsync(
            new ListAvailableTimeSlotsRequest
            {
                DoctorId = doctorId,
                FromDate = new Date { Year = today.Year, Month = today.Month, Day = today.Day },
                ToDate = ToDate(today.AddDays(20))
            },
            cancellationToken: TestContext.Current.CancellationToken);
        return response.TimeSlots;
    }

    public static Date ToDate(DateOnly date) => new() { Year = date.Year, Month = date.Month, Day = date.Day };
}
