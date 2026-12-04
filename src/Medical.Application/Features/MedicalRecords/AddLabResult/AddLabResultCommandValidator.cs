using FluentValidation;

namespace Medical.Application.Features.MedicalRecords.AddLabResult;

internal sealed class AddLabResultCommandValidator : AbstractValidator<AddLabResultCommand>
{
    public AddLabResultCommandValidator()
    {
        RuleFor(command => command.MedicalRecordId).NotEmpty();
        RuleFor(command => command.LabResult).NotNull().SetValidator(new LabResultDetailsValidator());
    }
}
