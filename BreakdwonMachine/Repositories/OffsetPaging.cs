using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Common;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

internal static class OffsetPaging
{
    public static async Task<PagedResponse<TResult>> ExecuteAsync<TEntity, TResult>(
        IQueryable<TEntity> filteredQuery,
        IQueryable<TEntity> orderedQuery,
        int page,
        int pageSize,
        Expression<Func<TEntity, TResult>> projection,
        CancellationToken cancellationToken = default)
    {
        var (items, totalItems) = await FetchPageAsync(
            filteredQuery,
            orderedQuery,
            page,
            pageSize,
            projection,
            cancellationToken);

        return new PagedResponse<TResult>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public static async Task<(List<TResult> Items, int TotalItems)> FetchPageAsync<TEntity, TResult>(
        IQueryable<TEntity> filteredQuery,
        IQueryable<TEntity> orderedQuery,
        int page,
        int pageSize,
        Expression<Func<TEntity, TResult>> projection,
        CancellationToken cancellationToken = default)
    {
        if (page <= 1)
        {
            var items = await orderedQuery
                .Take(pageSize)
                .Select(projection)
                .ToListAsync(cancellationToken);

            var totalItems = items.Count < pageSize
                ? items.Count
                : await filteredQuery.CountAsync(cancellationToken);

            return (items, totalItems);
        }

        var count = await filteredQuery.CountAsync(cancellationToken);
        var skip = (long)(page - 1) * pageSize;

        if (count == 0 || count <= skip)
        {
            return ([], count);
        }

        var pagedItems = await orderedQuery
            .Skip((int)skip)
            .Take(pageSize)
            .Select(projection)
            .ToListAsync(cancellationToken);

        return (pagedItems, count);
    }
}