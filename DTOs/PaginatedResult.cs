namespace EventsApi.DTOs;

public sealed record PaginatedResult<T>(
    int TotalCount,
    IReadOnlyList<T> Items,
    int Page)
{
    public int Count => Items.Count;
}
