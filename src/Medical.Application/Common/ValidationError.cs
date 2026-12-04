using Medical.Domain.Common;

namespace Medical.Application.Common;

/// <summary>A request failed validation; <see cref="Violations"/> lists every invalid field.</summary>
public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyList<FieldViolation> violations)
        : base("validation-failed", "One or more fields are invalid.", ErrorType.Validation) => Violations = violations;

    public IReadOnlyList<FieldViolation> Violations { get; }
}
