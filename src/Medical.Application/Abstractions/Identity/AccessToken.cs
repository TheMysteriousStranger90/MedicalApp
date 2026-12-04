namespace Medical.Application.Abstractions.Identity;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
