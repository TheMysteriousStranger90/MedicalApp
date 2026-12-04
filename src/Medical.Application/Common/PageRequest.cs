namespace Medical.Application.Common;

/// <summary>A page of a list. The page size is coerced into 1..<see cref="MaxPageSize"/>.</summary>
public sealed record PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public PageRequest(int pageSize, string? pageToken)
    {
        PageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);
        PageToken = string.IsNullOrWhiteSpace(pageToken) ? null : pageToken;
    }

    public int PageSize { get; }

    /// <summary>The opaque token of the next page from a previous response, or null for the first page.</summary>
    public string? PageToken { get; }
}
