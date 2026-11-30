namespace BreakdwonMachine.Dtos.Common;

public sealed class CursorPagedResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];

    public int PageSize { get; init; }

    public bool HasMore { get; init; }

    public string? NextCursor { get; init; }
}