using Google.Rpc;
using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Schedules;

public sealed class ScheduleTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task UpdateSchedule_BookedSlotOutsideNewHours_ReturnsFailedPrecondition()
    {
        var doctor = await factory.SignInDoctorAsync(1);
        var patient = await factory.RegisterPatientAsync();
        var ct = TestContext.Current.CancellationToken;
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];
        await new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token))
            .BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId }, cancellationToken: ct);
        var client = new ScheduleService.ScheduleServiceClient(factory.CreateInvoker(doctor.Token));

        await RpcAssert.FailsWithAsync(
            () => client.UpdateScheduleAsync(
                new UpdateScheduleRequest
                {
                    ScheduleId = slot.ScheduleId,
                    StartTime = new TimeOfDay { Hours = 14 },
                    EndTime = new TimeOfDay { Hours = 18 }
                },
                cancellationToken: ct).ResponseAsync,
            StatusCode.FailedPrecondition,
            "schedules.booked-slots-outside-new-hours");
    }

    [Fact]
    public async Task UpdateSchedule_OfAnotherDoctor_ReturnsNotFound()
    {
        var owner = await factory.SignInDoctorAsync(3);
        var other = await factory.SignInDoctorAsync(4);
        var slot = (await factory.FreeSlotsAsync(owner, owner.DoctorId))[0];
        var client = new ScheduleService.ScheduleServiceClient(factory.CreateInvoker(other.Token));

        await RpcAssert.FailsWithAsync(
            () => client.UpdateScheduleAsync(
                new UpdateScheduleRequest { ScheduleId = slot.ScheduleId, IsAvailable = false },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.NotFound,
            "schedules.not-found");
    }

    [Fact]
    public async Task ListAvailableTimeSlots_RangeLongerThanAMonth_ReturnsFieldViolation()
    {
        var patient = await factory.RegisterPatientAsync();
        var doctor = await factory.SignInDoctorAsync(1);
        var client = new ScheduleService.ScheduleServiceClient(factory.CreateInvoker(patient.Token));

        var status = await RpcAssert.FailsWithAsync(
            () => client.ListAvailableTimeSlotsAsync(
                new ListAvailableTimeSlotsRequest
                {
                    DoctorId = doctor.DoctorId,
                    FromDate = new Date { Year = 2030, Month = 1, Day = 1 },
                    ToDate = new Date { Year = 2030, Month = 3, Day = 1 }
                },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.InvalidArgument,
            "validation-failed");

        Assert.Contains(status.GetDetail<BadRequest>().FieldViolations, violation => violation.Field == "to");
    }
}
