using Grpc.Core;
using MediatR;
using Medical.Application.Features.Auth.Login;
using Medical.Application.Features.Auth.RegisterPatient;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authorization;

namespace Medical.GrpcService.Grpc.Services;

[AllowAnonymous]
internal sealed class AuthGrpcService(ISender sender) : AuthService.AuthServiceBase
{
    public override async Task<LoginResponse> Login(LoginRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var result = await sender.Send(new LoginCommand(request.Email, request.Password), context.CancellationToken);
        return new LoginResponse { AccessToken = result.Unwrap().ToContract() };
    }

    public override async Task<RegisterPatientResponse> RegisterPatient(RegisterPatientRequest request, ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var command = new RegisterPatientCommand(
            request.Email,
            request.Password,
            request.FullName,
            request.DateOfBirth.ToDateOnly("date_of_birth"),
            request.Gender.ToDomain("gender"),
            request.Phone,
            request.Address,
            request.EmergencyContact.NullIfEmpty());

        var result = await sender.Send(command, context.CancellationToken);
        return new RegisterPatientResponse { AccessToken = result.Unwrap().ToContract() };
    }
}
