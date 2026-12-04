namespace Medical.Application.Abstractions.Authentication;

/// <summary>The caller must be in at least one of the roles. Without it any authenticated caller may send the request.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequireRolesAttribute(params string[] roles) : Attribute
{
    public IReadOnlyList<string> Roles { get; } = roles;
}
