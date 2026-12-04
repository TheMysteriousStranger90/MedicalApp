using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Auth.ResendEmailConfirmation;

/// <summary>
/// Sends a new confirmation e-mail to the caller's own address. The account comes from the token, never from the
/// request, so the request cannot be used to probe or spam other addresses.
/// </summary>
[RequireRoles(Roles.Patient, Roles.Doctor, Roles.Administrator)]
public sealed record ResendEmailConfirmationCommand : ICommand;
