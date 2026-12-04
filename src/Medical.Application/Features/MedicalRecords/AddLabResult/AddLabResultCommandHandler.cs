using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords.AddLabResult;

internal sealed class AddLabResultCommandHandler(
    IMedicalRecordRepository records,
    IMedicalRecordQueries recordQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<AddLabResultCommand, MedicalRecordDto>
{
    public async Task<Result<MedicalRecordDto>> Handle(AddLabResultCommand command, CancellationToken cancellationToken)
    {
        var record = await records.GetByIdAsync(new MedicalRecordId(command.MedicalRecordId), cancellationToken);
        if (record is null || record.DoctorId != currentUser.DoctorId)
        {
            return MedicalRecordErrors.NotFound;
        }

        var added = record.AddLabResult(command.LabResult, calendar.Today);
        if (added.IsFailure)
        {
            return added.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? saved.Error : await recordQueries.LoadAsync(record.Id, currentUser, cancellationToken);
    }
}
