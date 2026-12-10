namespace ExamFlow.Application.DTOs.Student;

public class StudentCollectionSummaryResponseDto
{
    public long Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public long LecturerId { get; set; }
    public string LecturerName { get; set; } = null!;
    public long? SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public long? GradeLevelId { get; set; }
    public string? GradeLevelName { get; set; }
    public int ExamCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}
