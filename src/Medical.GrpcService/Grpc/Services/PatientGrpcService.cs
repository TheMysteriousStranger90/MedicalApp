using Grpc.Core;
using MediatR;
using Medical.Application.Common;
using Medical.Application.Features.Patients.GetPatient;
using Medical.Application.Features.Patients.ListPatients;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authorization;

namespace Medical.GrpcService.Grpc.Services;

[Authorize]
internal sealed class PatientGrpcService(ISender sender) : PatientService.PatientServiceBase
{
    public override async Task<GetPatientResponse> GetPatient(GetPatientRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new GetPatientQuery(RequestParsing.ParseId(request.PatientId, "patient_id"));
        var patient = (await sender.Send(query, context.CancellationToken)).Unwrap();
        return new GetPatientResponse { Patient = patient.ToContract() };
    }

    public override async Task<ListPatientsResponse> ListPatients(ListPatientsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListPatientsQuery(new PageRequest(request.PageSize, request.PageToken));
        var page = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListPatientsResponse { NextPageToken = page.NextPageToken ?? string.Empty };
        response.Patients.AddRange(page.Items.Select(patient => patient.ToContract()));
        return response;
    }
}
