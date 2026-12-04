using Grpc.Core;
using MediatR;
using Medical.Application.Features.Schedules.CreateSchedule;
using Medical.Application.Features.Schedules.DeleteSchedule;
using Medical.Application.Features.Schedules.GetSchedule;
using Medical.Application.Features.Schedules.ListAvailableTimeSlots;
using Medical.Application.Features.Schedules.ListSchedules;
using Medical.Application.Features.Schedules.UpdateSchedule;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authorization;

namespace Medical.GrpcService.Grpc.Services;

[Authorize]
internal sealed class ScheduleGrpcService(ISender sender) : ScheduleService.ScheduleServiceBase
{
    public override async Task<CreateScheduleResponse> CreateSchedule(CreateScheduleRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new CreateScheduleCommand(
            RequestParsing.ParseOptionalId(request.DoctorId, "doctor_id"),
            request.DayOfWeek.ToDayOfWeek("day_of_week"),
            request.StartTime.ToTimeOnly("start_time"),
            request.EndTime.ToTimeOnly("end_time"),
            request.SlotDurationMinutes,
            request.ValidFrom.ToOptionalDateOnly("valid_from"),
            request.ValidTo.ToOptionalDateOnly("valid_to"),
            request.Notes.NullIfEmpty());

        var schedule = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new CreateScheduleResponse { Schedule = schedule.ToContract() };
    }

    public override async Task<GetScheduleResponse> GetSchedule(GetScheduleRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new GetScheduleQuery(RequestParsing.ParseId(request.ScheduleId, "schedule_id"));
        var schedule = (await sender.Send(query, context.CancellationToken)).Unwrap();
        return new GetScheduleResponse { Schedule = schedule.ToContract() };
    }

    public override async Task<ListSchedulesResponse> ListSchedules(ListSchedulesRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListSchedulesQuery(RequestParsing.ParseId(request.DoctorId, "doctor_id"));
        var schedules = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListSchedulesResponse();
        response.Schedules.AddRange(schedules.Select(schedule => schedule.ToContract()));
        return response;
    }

    public override async Task<UpdateScheduleResponse> UpdateSchedule(UpdateScheduleRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new UpdateScheduleCommand(
            RequestParsing.ParseId(request.ScheduleId, "schedule_id"),
            request.HasDayOfWeek ? request.DayOfWeek.ToDayOfWeek("day_of_week") : null,
            request.StartTime.ToOptionalTimeOnly("start_time"),
            request.EndTime.ToOptionalTimeOnly("end_time"),
            request.HasSlotDurationMinutes ? request.SlotDurationMinutes : null,
            request.HasIsAvailable ? request.IsAvailable : null,
            request.HasNotes ? request.Notes : null);

        var schedule = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new UpdateScheduleResponse { Schedule = schedule.ToContract() };
    }

    public override async Task<DeleteScheduleResponse> DeleteSchedule(DeleteScheduleRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new DeleteScheduleCommand(RequestParsing.ParseId(request.ScheduleId, "schedule_id"));
        (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new DeleteScheduleResponse();
    }

    public override async Task<ListAvailableTimeSlotsResponse> ListAvailableTimeSlots(
        ListAvailableTimeSlotsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListAvailableTimeSlotsQuery(
            RequestParsing.ParseId(request.DoctorId, "doctor_id"),
            request.FromDate.ToDateOnly("from_date"),
            request.ToDate.ToDateOnly("to_date"));
        var slots = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListAvailableTimeSlotsResponse();
        response.TimeSlots.AddRange(slots.Select(slot => slot.ToContract()));
        return response;
    }
}
