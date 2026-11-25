using M2K.Application.Common.Models;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Common.Extensions;

public static class QueryableExtensions
{
    /// <summary>
    /// Executes a count and pagination slice asynchronously on an EF Core queryable.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PagedRequest pagedRequest,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            return PagedResult<T>.Empty(pagedRequest.PageNumber, pagedRequest.PageSize);
        }

        var items = await query
            .Skip(pagedRequest.Skip)
            .Take(pagedRequest.Take)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, totalCount, pagedRequest.PageNumber, pagedRequest.PageSize);
    }
}
