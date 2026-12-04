using Grpc.Core;
using MediatR;
using Medical.Application.Common;
using Medical.Application.Features.Doctors.GetDoctor;
using Medical.Application.Features.Doctors.ListAvailableDoctors;
using Medical.Application.Features.Doctors.ListDoctors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authorization;

namespace Medical.GrpcService.Grpc.Services;

[Authorize]
internal sealed class DoctorGrpcService(ISender sender) : DoctorService.DoctorServiceBase
{
    public override async Task<ListDoctorsResponse> ListDoctors(ListDoctorsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListDoctorsQuery(request.Specialization.NullIfEmpty(), new PageRequest(request.PageSize, request.PageToken));
        var page = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListDoctorsResponse { NextPageToken = page.NextPageToken ?? string.Empty };
        response.Doctors.AddRange(page.Items.Select(doctor => doctor.ToContract()));
        return response;
    }

    public override async Task<GetDoctorResponse> GetDoctor(GetDoctorRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new GetDoctorQuery(RequestParsing.ParseId(request.DoctorId, "doctor_id"));
        var doctor = (await sender.Send(query, context.CancellationToken)).Unwrap();
        return new GetDoctorResponse { Doctor = doctor.ToContract() };
    }

    public override async Task<ListAvailableDoctorsResponse> ListAvailableDoctors(ListAvailableDoctorsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListAvailableDoctorsQuery(request.Date.ToDateOnly("date"), request.Specialization.NullIfEmpty());
        var doctors = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListAvailableDoctorsResponse();
        response.Doctors.AddRange(doctors.Select(doctor => doctor.ToContract()));
        return response;
    }
}
