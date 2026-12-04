using Grpc.Core;
using MediatR;
using Medical.Application.Common;
using Medical.Application.Features.Appointments;
using Medical.Application.Features.Appointments.BookAppointment;
using Medical.Application.Features.Appointments.CancelAppointment;
using Medical.Application.Features.Appointments.CompleteAppointment;
using Medical.Application.Features.Appointments.GetAppointment;
using Medical.Application.Features.Appointments.ListAppointments;
using Medical.Application.Features.Appointments.MarkAppointmentPaid;
using Medical.Application.Features.Appointments.UpdateAppointment;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authorization;

namespace Medical.GrpcService.Grpc.Services;

[Authorize]
internal sealed class AppointmentGrpcService(ISender sender) : AppointmentService.AppointmentServiceBase
{
    public override async Task<BookAppointmentResponse> BookAppointment(BookAppointmentRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new BookAppointmentCommand(RequestParsing.ParseId(request.TimeSlotId, "time_slot_id"), request.Symptoms.NullIfEmpty());
        var appointment = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new BookAppointmentResponse { Appointment = appointment.ToContract() };
    }

    public override async Task<GetAppointmentResponse> GetAppointment(GetAppointmentRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new GetAppointmentQuery(RequestParsing.ParseId(request.AppointmentId, "appointment_id"));
        var appointment = (await sender.Send(query, context.CancellationToken)).Unwrap();
        return new GetAppointmentResponse { Appointment = appointment.ToContract() };
    }

    public override async Task<ListAppointmentsResponse> ListAppointments(ListAppointmentsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var filter = new AppointmentFilter(
            request.Status.ToDomainFilter(),
            request.StartTimeFrom.ToOptionalDateTimeOffset(),
            request.StartTimeTo.ToOptionalDateTimeOffset());
        var query = new ListAppointmentsQuery(filter, new PageRequest(request.PageSize, request.PageToken));
        var page = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListAppointmentsResponse { NextPageToken = page.NextPageToken ?? string.Empty };
        response.Appointments.AddRange(page.Items.Select(appointment => appointment.ToContract()));
        return response;
    }

    public override async Task<UpdateAppointmentResponse> UpdateAppointment(UpdateAppointmentRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new UpdateAppointmentCommand(
            RequestParsing.ParseId(request.AppointmentId, "appointment_id"),
            request.HasSymptoms ? request.Symptoms : null,
            request.HasNotes ? request.Notes : null);
        var appointment = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new UpdateAppointmentResponse { Appointment = appointment.ToContract() };
    }

    public override async Task<CancelAppointmentResponse> CancelAppointment(CancelAppointmentRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new CancelAppointmentCommand(RequestParsing.ParseId(request.AppointmentId, "appointment_id"), request.Reason.NullIfEmpty());
        var appointment = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new CancelAppointmentResponse { Appointment = appointment.ToContract() };
    }

    public override async Task<CompleteAppointmentResponse> CompleteAppointment(CompleteAppointmentRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new CompleteAppointmentCommand(
            RequestParsing.ParseId(request.AppointmentId, "appointment_id"),
            request.Diagnosis,
            request.Treatment,
            request.Prescriptions.NullIfEmpty(),
            request.Notes.NullIfEmpty());
        var result = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new CompleteAppointmentResponse
        {
            Appointment = result.Appointment.ToContract(),
            MedicalRecordId = result.MedicalRecordId.ToString()
        };
    }

    public override async Task<MarkAppointmentPaidResponse> MarkAppointmentPaid(MarkAppointmentPaidRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new MarkAppointmentPaidCommand(RequestParsing.ParseId(request.AppointmentId, "appointment_id"));
        var appointment = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new MarkAppointmentPaidResponse { Appointment = appointment.ToContract() };
    }
}
