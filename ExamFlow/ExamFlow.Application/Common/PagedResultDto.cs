namespace ExamFlow.Application.Common;

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();

    public PaginationDto Pagination { get; set; } = new();

    public object? Meta { get; set; }
}
