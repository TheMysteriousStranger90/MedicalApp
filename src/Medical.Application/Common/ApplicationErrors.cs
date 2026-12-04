using Medical.Domain.Common;

namespace Medical.Application.Common;

/// <summary>General failures that are not tied to one business area.</summary>
public static class ApplicationErrors
{
    public static readonly Error Unauthenticated = Error.Unauthorized("unauthenticated", "The request requires a signed-in caller.");

    public static readonly Error PermissionDenied = Error.Forbidden("permission-denied", "The caller is not allowed to perform this operation.");

    public static readonly Error InvalidPageToken = Error.Validation("invalid-page-token", "The page token is not valid for this request.");

    public static readonly Error ConcurrencyConflict =
        Error.Conflict("concurrency-conflict", "The data was changed by another request. Reload it and try again.");
}
