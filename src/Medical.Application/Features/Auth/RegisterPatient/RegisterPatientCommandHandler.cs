using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Application.Features.Notifications.EmailConfirmation;
using Medical.Domain.Common;
using Medical.Domain.Patients;

namespace Medical.Application.Features.Auth.RegisterPatient;

/// <summary>
/// Creates the sign-in account, the patient profile and the request for a confirmation e-mail in one transaction, then
/// signs the patient in (an unconfirmed address does not block sign-in).
/// </summary>
internal sealed class RegisterPatientCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    IPatientRepository patients,
    IOutbox outbox,
    IUnitOfWork unitOfWork,
    ClinicCalendar calendar) : ICommandHandler<RegisterPatientCommand, AuthenticationResult>
{
    public async Task<Result<AuthenticationResult>> Handle(RegisterPatientCommand command, CancellationToken cancellationToken)
    {
        var details = new PatientDetails(
            command.FullName, command.DateOfBirth, command.Gender, command.Phone, command.Address, command.EmergencyContact);

        var registered = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var userId = await identityService.CreateUserAsync(command.Email, command.Password, Roles.Patient, ct);
                if (userId.IsFailure)
                {
                    return Result.Failure<Patient>(userId.Error);
                }

                var patient = Patient.Register(userId.Value, details, calendar.Today);
                if (patient.IsFailure)
                {
                    return patient;
                }

                patients.Add(patient.Value);
                outbox.Enqueue(new EmailConfirmationRequested(userId.Value.Value));
                var saved = await unitOfWork.SaveChangesAsync(ct);
                return saved.IsSuccess ? patient : Result.Failure<Patient>(saved.Error);
            },
            cancellationToken);

        if (registered.IsFailure)
        {
            return registered.Error;
        }

        var patient = registered.Value;
        var user = new AuthenticatedUser(patient.UserId, command.Email, [Roles.Patient], EmailConfirmed: false);
        var token = tokenService.Issue(user, null, patient.Id);
        return new AuthenticationResult(
            token.Token, token.ExpiresAt, patient.UserId.Value, user.Roles, null, patient.Id.Value, EmailVerified: false);
    }
}
