using FluentValidation;

namespace Medical.Application.Features.Auth.RegisterPatient;

internal sealed class RegisterPatientCommandValidator : AbstractValidator<RegisterPatientCommand>
{
    public RegisterPatientCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(command => command.FullName).NotEmpty();
        RuleFor(command => command.Gender).IsInEnum();
        RuleFor(command => command.Phone).NotEmpty();
        RuleFor(command => command.Address).NotEmpty();
    }
}
