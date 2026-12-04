using System.Diagnostics.CodeAnalysis;

namespace Medical.Domain.Common;

/// <summary>An expected failure with a stable, machine-readable code in the form <c>area.reason</c>.</summary>
/// <remarks>Not sealed: outer layers add details (for example field violations) in derived records.</remarks>
[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Only C# code consumes the domain; \"Error\" is the established name of this result type.")]
public record Error(string Code, string Description, ErrorType Type)
{
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);

    public static Error RuleViolation(string code, string description) => new(code, description, ErrorType.RuleViolation);

    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);

    public static Error Unauthorized(string code, string description) => new(code, description, ErrorType.Unauthorized);
}
