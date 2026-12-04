namespace Medical.Domain.Common;

/// <summary>The category of an expected failure; adapters map it to a transport status.</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    RuleViolation,
    Forbidden,
    Unauthorized
}
