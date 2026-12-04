using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Patients;

namespace Medical.Application.Features.Auth.RegisterPatient;

[AllowAnonymous]
public sealed record RegisterPatientCommand(
    string Email,
    string Password,
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string Phone,
    string Address,
    string? EmergencyContact) : ICommand<AuthenticationResult>;
