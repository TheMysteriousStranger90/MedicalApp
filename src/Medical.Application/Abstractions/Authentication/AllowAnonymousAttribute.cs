namespace Medical.Application.Abstractions.Authentication;

/// <summary>Marks a request that anonymous callers may send (sign-in and registration only).</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AllowAnonymousAttribute : Attribute;
