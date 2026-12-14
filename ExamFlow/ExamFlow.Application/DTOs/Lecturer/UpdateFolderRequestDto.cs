namespace ExamFlow.Application.DTOs.Lecturer;

public class UpdateFolderRequestDto
{
    public string? Name { get; set; }

    public int? SortOrder { get; set; }

    public long? ParentId { get; set; }
}
