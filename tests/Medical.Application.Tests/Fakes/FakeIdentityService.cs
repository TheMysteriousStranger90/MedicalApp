using Medical.Application.Abstractions.Identity;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Fakes;

/// <summary>Knows the e-mail addresses of a few accounts; the sign-in operations are not used by notification tests.</summary>
internal sealed class FakeIdentityService : IIdentityService
{
    private readonly Dictionary<UserId, UserEmail> emails = [];

    public void AddEmail(UserId userId, string address, bool isConfirmed = true) => emails[userId] = new UserEmail(address, isConfirmed);

    public Task<UserEmail?> GetEmailAsync(UserId userId, CancellationToken cancellationToken) =>
        Task.FromResult(emails.GetValueOrDefault(userId));

    public Task<Result<UserId>> CreateUserAsync(string email, string password, string role, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Result<AuthenticatedUser>> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Result<string>> GenerateEmailConfirmationTokenAsync(UserId userId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Result> ConfirmEmailAsync(UserId userId, string token, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
