namespace ExamFlow.Application.DTOs.Lecturer;

public class CreateFolderRequestDto
{
    public long? ParentId { get; set; }

    public long? SubjectId { get; set; }

    public long? GradeLevelId { get; set; }

    public string? Name { get; set; }

    public int SortOrder { get; set; }
}
