namespace StudentCourses.Application.Common.Paging;

/// <summary>One page of a list (MR-01): <c>{ items, page, pageSize, totalCount, totalPages }</c>.</summary>
public sealed record PagedResponse<T>
{
    public PagedResponse(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);

        Items = items;
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalCount { get; }

    /// <summary>0 when there are no rows; a page beyond the last is valid and simply has no items (EC-EN-10).</summary>
    public int TotalPages => (int)((TotalCount + (long)PageSize - 1) / PageSize);

    /// <summary>Builds a response for <paramref name="request"/>; the request must already be validated.</summary>
    public static PagedResponse<T> For(PageRequest request, IReadOnlyList<T> items, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new PagedResponse<T>(items, request.Page, request.PageSize, totalCount);
    }
}
