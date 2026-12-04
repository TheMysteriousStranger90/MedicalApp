namespace Medical.Application.Common;

public sealed record Page<T>(IReadOnlyList<T> Items, string? NextPageToken);
