using FluentValidation;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords;

internal sealed class LabResultDetailsValidator : AbstractValidator<LabResultDetails>
{
    public LabResultDetailsValidator()
    {
        RuleFor(details => details.TestName).NotEmpty();
        RuleFor(details => details.TestResult).NotEmpty();
    }
}
