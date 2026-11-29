namespace StudentCourses.Application.Common.Paging;

/// <summary>
/// Paging input for list endpoints (MR-01, decision D-01). Bound from <c>?page=&amp;pageSize=</c>;
/// validated by <see cref="PageRequestValidator"/> before use. Out-of-range values are rejected, not clamped.
/// </summary>
public sealed record PageRequest(int Page = PageRequest.DefaultPage, int PageSize = PageRequest.DefaultPageSize)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Rows to skip for this page. Only meaningful for a validated request.</summary>
    public int Skip => (Page - 1) * PageSize;
}
