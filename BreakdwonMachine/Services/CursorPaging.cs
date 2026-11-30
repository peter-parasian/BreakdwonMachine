using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Services;

public static class CursorPaging
{
    public static CursorPagedResponse<T> BuildResponse<T>(
        IReadOnlyList<T> fetchedItems,
        int pageSize,
        CursorCodec cursorCodec,
        Func<T, DateTime> timestampSelector,
        Func<T, int> idSelector)
    {
        var hasMore = fetchedItems.Count > pageSize;
        var items = hasMore
            ? fetchedItems.Take(pageSize).ToList()
            : fetchedItems;

        string? nextCursor = null;
        if (hasMore && items.Count > 0)
        {
            var lastItem = items[^1];
            nextCursor = cursorCodec.Encode(timestampSelector(lastItem), idSelector(lastItem));
        }

        return new CursorPagedResponse<T>
        {
            Items = items,
            PageSize = pageSize,
            HasMore = hasMore,
            NextCursor = nextCursor
        };
    }
}