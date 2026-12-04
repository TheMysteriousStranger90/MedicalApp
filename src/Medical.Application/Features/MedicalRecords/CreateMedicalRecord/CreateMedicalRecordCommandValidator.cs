using FluentValidation;

namespace Medical.Application.Features.MedicalRecords.CreateMedicalRecord;

internal sealed class CreateMedicalRecordCommandValidator : AbstractValidator<CreateMedicalRecordCommand>
{
    public CreateMedicalRecordCommandValidator()
    {
        RuleFor(command => command.PatientId).NotEmpty();
        RuleFor(command => command.Diagnosis).NotEmpty();
        RuleFor(command => command.Treatment).NotEmpty();
        RuleForEach(command => command.LabResults).SetValidator(new LabResultDetailsValidator());
    }
}
