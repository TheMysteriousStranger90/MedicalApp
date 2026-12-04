using Medical.Application.Common;
using Medical.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal static class Paging
{
    /// <summary>Reads one page of an ordered query; asks for one extra row to know whether another page exists.</summary>
    public static async Task<Result<Page<TRow>>> ToPageAsync<TRow>(this IQueryable<TRow> ordered, PageRequest page, CancellationToken cancellationToken)
    {
        if (!OffsetPageToken.TryRead(page.PageToken, out var offset))
        {
            return ApplicationErrors.InvalidPageToken;
        }

        var rows = await ordered.Skip(offset).Take(page.PageSize + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > page.PageSize;
        var items = hasMore ? rows[..page.PageSize] : rows;
        return new Page<TRow>(items, hasMore ? OffsetPageToken.Create(offset + page.PageSize) : null);
    }

    public static Result<Page<TItem>> Map<TRow, TItem>(this Result<Page<TRow>> page, Func<TRow, TItem> map) =>
        page.IsSuccess
            ? new Page<TItem>([.. page.Value.Items.Select(map)], page.Value.NextPageToken)
            : Result.Failure<Page<TItem>>(page.Error);
}
