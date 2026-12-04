using Grpc.Core;
using Medical.Contracts.V1;

namespace Medical.Client.Tests.Infrastructure;

/// <summary>
/// Stands in for the backend's AuthService (the generated client's methods are virtual). A configured
/// <see cref="RpcException"/> is thrown from the call, as the real client does.
/// </summary>
internal sealed class FakeAuthServiceClient : AuthService.AuthServiceClient
{
    public RpcException? ConfirmEmailFailure { get; init; }

    public List<ConfirmEmailRequest> ConfirmEmailRequests { get; } = [];

    public int ResendEmailConfirmationCalls { get; private set; }

    public override AsyncUnaryCall<ConfirmEmailResponse> ConfirmEmailAsync(ConfirmEmailRequest request, CallOptions options)
    {
        ConfirmEmailRequests.Add(request);
        return Call(ConfirmEmailFailure is null ? Task.FromResult(new ConfirmEmailResponse()) : Task.FromException<ConfirmEmailResponse>(ConfirmEmailFailure));
    }

    public override AsyncUnaryCall<ResendEmailConfirmationResponse> ResendEmailConfirmationAsync(
        ResendEmailConfirmationRequest request, CallOptions options)
    {
        ResendEmailConfirmationCalls++;
        return Call(Task.FromResult(new ResendEmailConfirmationResponse()));
    }

    private static AsyncUnaryCall<TResponse> Call<TResponse>(Task<TResponse> response) =>
        new(response, Task.FromResult(new Metadata()), () => Status.DefaultSuccess, () => new Metadata(), () => { });
}
