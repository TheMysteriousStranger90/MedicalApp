using Grpc.Core;
using MediatR;
using Medical.Application.Common;
using Medical.Application.Features.MedicalRecords.AddLabResult;
using Medical.Application.Features.MedicalRecords.CreateMedicalRecord;
using Medical.Application.Features.MedicalRecords.GetMedicalRecord;
using Medical.Application.Features.MedicalRecords.ListMedicalRecords;
using Medical.Contracts.V1;
using Medical.Domain.MedicalRecords;
using Microsoft.AspNetCore.Authorization;
using MedicalRecordMessage = Medical.Contracts.V1.MedicalRecord;

namespace Medical.GrpcService.Grpc.Services;

[Authorize]
internal sealed class MedicalRecordGrpcService(ISender sender) : MedicalRecordService.MedicalRecordServiceBase
{
    public override async Task<ListMedicalRecordsResponse> ListMedicalRecords(ListMedicalRecordsRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new ListMedicalRecordsQuery(
            RequestParsing.ParseId(request.PatientId, "patient_id"),
            new PageRequest(request.PageSize, request.PageToken));
        var page = (await sender.Send(query, context.CancellationToken)).Unwrap();

        var response = new ListMedicalRecordsResponse { NextPageToken = page.NextPageToken ?? string.Empty };
        response.MedicalRecords.AddRange(page.Items.Select(record => record.ToContract()));
        return response;
    }

    public override async Task<GetMedicalRecordResponse> GetMedicalRecord(GetMedicalRecordRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var query = new GetMedicalRecordQuery(RequestParsing.ParseId(request.MedicalRecordId, "medical_record_id"));
        var record = (await sender.Send(query, context.CancellationToken)).Unwrap();
        return new GetMedicalRecordResponse { MedicalRecord = record.ToContract() };
    }

    public override async Task<CreateMedicalRecordResponse> CreateMedicalRecord(CreateMedicalRecordRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new CreateMedicalRecordCommand(
            RequestParsing.ParseId(request.PatientId, "patient_id"),
            request.Diagnosis,
            request.Treatment,
            request.Prescriptions.NullIfEmpty(),
            request.Notes.NullIfEmpty(),
            [.. request.LabResults.Select((input, index) => ToDetails(input, $"lab_results[{index}]"))]);
        var record = (await sender.Send(command, context.CancellationToken)).Unwrap();
        return new CreateMedicalRecordResponse { MedicalRecord = record.ToContract() };
    }

    public override async Task<AddLabResultResponse> AddLabResult(AddLabResultRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var labResult = request.LabResult ?? throw ErrorMapping.InvalidArgument("lab_result", "Is required.");
        var command = new AddLabResultCommand(
            RequestParsing.ParseId(request.MedicalRecordId, "medical_record_id"),
            ToDetails(labResult, "lab_result"));
        MedicalRecordMessage record = (await sender.Send(command, context.CancellationToken)).Unwrap().ToContract();
        return new AddLabResultResponse { MedicalRecord = record };
    }

    private static LabResultDetails ToDetails(LabResultInput input, string field) => new(
        input.TestName,
        input.Result,
        input.ReferenceRange,
        input.TestDate.ToDateOnly($"{field}.test_date"),
        input.IsAbnormal,
        input.LabName.NullIfEmpty(),
        input.Comments.NullIfEmpty());
}
