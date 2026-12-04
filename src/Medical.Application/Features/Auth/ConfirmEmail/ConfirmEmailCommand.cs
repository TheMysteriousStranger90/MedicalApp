using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Auth.ConfirmEmail;

/// <summary>Confirms an e-mail address with the user id and token from the confirmation link; the link works without signing in.</summary>
[AllowAnonymous]
public sealed record ConfirmEmailCommand(Guid UserId, string Token) : ICommand;
