using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Application.Features.Patients;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Application.Features.MedicalRecords.CreateMedicalRecord;

internal sealed class CreateMedicalRecordCommandHandler(
    IMedicalRecordRepository records,
    IMedicalRecordQueries recordQueries,
    IPatientQueries patients,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<CreateMedicalRecordCommand, MedicalRecordDto>
{
    public async Task<Result<MedicalRecordDto>> Handle(CreateMedicalRecordCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.DoctorId is not { } doctorId)
        {
            return ApplicationErrors.PermissionDenied;
        }

        var patientId = new PatientId(command.PatientId);
        if (!await patients.IsVisibleAsync(patientId, AccessScope.For(currentUser), cancellationToken))
        {
            return PatientErrors.NotFound;
        }

        var findings = new ClinicalFindings(command.Diagnosis, command.Treatment, command.Prescriptions, command.Notes);
        var created = MedicalRecord.Create(patientId, doctorId, findings, calendar.Now);
        if (created.IsFailure)
        {
            return created.Error;
        }

        var record = created.Value;
        foreach (var labResult in command.LabResults)
        {
            var added = record.AddLabResult(labResult, calendar.Today);
            if (added.IsFailure)
            {
                return added.Error;
            }
        }

        records.Add(record);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? saved.Error : await recordQueries.LoadAsync(record.Id, currentUser, cancellationToken);
    }
}
