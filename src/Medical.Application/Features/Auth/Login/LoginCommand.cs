using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Auth.Login;

[AllowAnonymous]
public sealed record LoginCommand(string Email, string Password) : ICommand<AuthenticationResult>;
