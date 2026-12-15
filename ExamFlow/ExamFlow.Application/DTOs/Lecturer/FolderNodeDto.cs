namespace ExamFlow.Application.DTOs.Lecturer;

public class FolderNodeDto
{
    public long Id { get; set; }

    public long? ParentId { get; set; }

    public byte Level { get; set; }

    public long? SubjectId { get; set; }

    public string? SubjectName { get; set; }

    public long? GradeLevelId { get; set; }

    public string? GradeLevelName { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public int ExamCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
