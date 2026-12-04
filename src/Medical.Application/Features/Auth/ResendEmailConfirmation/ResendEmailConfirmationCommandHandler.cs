using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Features.Notifications.EmailConfirmation;
using Medical.Domain.Common;

namespace Medical.Application.Features.Auth.ResendEmailConfirmation;

/// <summary>Queues a confirmation e-mail unless the address is already confirmed (then it succeeds without one).</summary>
internal sealed class ResendEmailConfirmationCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService,
    IOutbox outbox,
    IUnitOfWork unitOfWork) : ICommandHandler<ResendEmailConfirmationCommand>
{
    public async Task<Result> Handle(ResendEmailConfirmationCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var email = await identityService.GetEmailAsync(userId, cancellationToken);
        if (email is null or { IsConfirmed: true })
        {
            return Result.Success();
        }

        outbox.Enqueue(new EmailConfirmationRequested(userId.Value));
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
