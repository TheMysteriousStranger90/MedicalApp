namespace Medical.Application.Abstractions.Identity;

/// <summary>The e-mail address of an account and whether its owner has confirmed it.</summary>
public sealed record UserEmail(string Address, bool IsConfirmed);
