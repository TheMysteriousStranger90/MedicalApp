using Medical.Contracts.V1;
using Medical.Domain.Appointments;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.GrpcService.IntegrationTests.Appointments;

public sealed class CancelAppointmentTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task CancelAppointment_ByPatient_StoresPatientAsInitiator()
    {
        var doctor = await factory.SignInDoctorAsync(5);
        var patient = await factory.RegisterPatientAsync();
        var appointmentId = await BookAsync(doctor, patient, slotIndex: 0);
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));

        await client.CancelAppointmentAsync(
            new CancelAppointmentRequest { AppointmentId = appointmentId },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(CancellationInitiator.Patient, await LoadCancelledByAsync(appointmentId));
    }

    [Fact]
    public async Task CancelAppointment_ByDoctor_StoresClinicAsInitiator()
    {
        var doctor = await factory.SignInDoctorAsync(5);
        var patient = await factory.RegisterPatientAsync();
        var appointmentId = await BookAsync(doctor, patient, slotIndex: 1);
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(doctor.Token));

        await client.CancelAppointmentAsync(
            new CancelAppointmentRequest { AppointmentId = appointmentId },
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(CancellationInitiator.Clinic, await LoadCancelledByAsync(appointmentId));
    }

    private async Task<string> BookAsync(AccessToken doctor, AccessToken patient, int slotIndex)
    {
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[slotIndex];
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));
        var booked = await client.BookAppointmentAsync(
            new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId },
            cancellationToken: TestContext.Current.CancellationToken);
        return booked.Appointment.AppointmentId;
    }

    private async Task<CancellationInitiator?> LoadCancelledByAsync(string appointmentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedicalDbContext>();
        var id = new AppointmentId(Guid.Parse(appointmentId));
        return await db.Appointments.AsNoTracking()
            .Where(appointment => appointment.Id == id)
            .Select(appointment => appointment.CancelledBy)
            .SingleAsync(TestContext.Current.CancellationToken);
    }
}
