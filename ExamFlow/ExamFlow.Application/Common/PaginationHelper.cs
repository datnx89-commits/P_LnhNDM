namespace ExamFlow.Application.Common;

public static class PaginationHelper
{
    public static (int Page, int PageSize) Normalize(int page, int pageSize, int defaultPageSize = 20, int maxPageSize = 100)
    {
        int safePage = page < 1 ? 1 : page;
        int safePageSize = pageSize < 1 ? defaultPageSize : Math.Min(pageSize, maxPageSize);
        return (safePage, safePageSize);
    }

    public static PagedResultDto<T> CreateResult<T>(List<T> items, int page, int pageSize, int totalItems, object? meta = null)
    {
        int totalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize);
        return new PagedResultDto<T>
        {
            Items = items,
            Pagination = new PaginationDto
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            },
            Meta = meta
        };
    }
}
