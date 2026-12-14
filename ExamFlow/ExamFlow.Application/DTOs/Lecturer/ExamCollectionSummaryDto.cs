namespace ExamFlow.Application.DTOs.Lecturer;

public class ExamCollectionSummaryDto
{
    public long Id { get; set; }

    public long? SubjectId { get; set; }

    public string SubjectName { get; set; } = string.Empty;

    public long? GradeLevelId { get; set; }

    public string GradeLevelName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public string? ShareSlug { get; set; }

    public int ExamCount { get; set; }

    public DateTime UpdatedAt { get; set; }
}
