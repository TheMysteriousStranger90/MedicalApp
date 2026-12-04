using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Features.Doctors;
using Medical.Application.Features.Patients;
using Medical.Domain.Common;

namespace Medical.Application.Features.Auth.Login;

internal sealed class LoginCommandHandler(
    IIdentityService identityService,
    ITokenService tokenService,
    IDoctorQueries doctors,
    IPatientQueries patients) : ICommandHandler<LoginCommand, AuthenticationResult>
{
    public async Task<Result<AuthenticationResult>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var authenticated = await identityService.CheckCredentialsAsync(command.Email, command.Password, cancellationToken);
        if (authenticated.IsFailure)
        {
            return authenticated.Error;
        }

        var user = authenticated.Value;
        var doctorId = await doctors.FindIdByUserIdAsync(user.UserId, cancellationToken);
        var patientId = await patients.FindIdByUserIdAsync(user.UserId, cancellationToken);
        var token = tokenService.Issue(user, doctorId, patientId);

        return new AuthenticationResult(
            token.Token, token.ExpiresAt, user.UserId.Value, user.Roles, doctorId?.Value, patientId?.Value, user.EmailConfirmed);
    }
}
