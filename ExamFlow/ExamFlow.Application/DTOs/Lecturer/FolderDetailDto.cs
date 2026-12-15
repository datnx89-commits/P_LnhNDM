namespace ExamFlow.Application.DTOs.Lecturer;

public class FolderDetailDto
{
    public long Id { get; set; }
    public long? ParentId { get; set; }
    public byte Level { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public string? SubjectName { get; set; }
    public string? GradeLevelName { get; set; }
    public int SortOrder { get; set; }
    public int SubfolderCount { get; set; }
    public int DirectExamCount { get; set; }
    public int TotalExamCount { get; set; }
    public int PublicExamCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
