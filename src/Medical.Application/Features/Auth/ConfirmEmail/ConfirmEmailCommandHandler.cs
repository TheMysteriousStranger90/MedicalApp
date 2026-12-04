using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;

namespace Medical.Application.Features.Auth.ConfirmEmail;

internal sealed class ConfirmEmailCommandHandler(IIdentityService identityService) : ICommandHandler<ConfirmEmailCommand>
{
    public Task<Result> Handle(ConfirmEmailCommand command, CancellationToken cancellationToken) =>
        identityService.ConfirmEmailAsync(new UserId(command.UserId), command.Token, cancellationToken);
}
