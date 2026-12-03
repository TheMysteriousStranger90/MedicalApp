namespace Medical.Domain.Common;

/// <summary>An expected failure with a stable, machine-readable code in the form <c>area.reason</c>.</summary>
public sealed record Error(string Code, string Description, ErrorType Type)
{
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);

    public static Error RuleViolation(string code, string description) => new(code, description, ErrorType.RuleViolation);

    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
}
