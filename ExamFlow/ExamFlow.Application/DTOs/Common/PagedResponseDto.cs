namespace ExamFlow.Application.DTOs.Common;

public class PagedResponseDto<T>
{
    public List<T> Items { get; set; } = new();
    public PaginationMetadataDto Pagination { get; set; } = new();
    public Dictionary<string, object>? Meta { get; set; }
}
