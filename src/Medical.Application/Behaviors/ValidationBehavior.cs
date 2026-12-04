using FluentValidation;
using MediatR;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Behaviors;

/// <summary>Validates the shape of a request at the edge; business rules stay in the domain.</summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IFailureFactory<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        List<FieldViolation> violations = [];
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            violations.AddRange(result.Errors.Select(failure => new FieldViolation(failure.PropertyName, failure.ErrorMessage)));
        }

        return violations.Count == 0
            ? await next(cancellationToken)
            : TResponse.CreateFailure(new ValidationError(violations));
    }
}
